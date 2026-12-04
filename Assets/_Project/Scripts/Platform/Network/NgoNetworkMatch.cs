using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using PingPong.Core;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace PingPong.Platform.Network
{
    public sealed class NgoNetworkMatch : MonoBehaviour, INetworkMatch
    {
        const string StateMessage = "pp.state";
        const string StrikeMessage = "pp.strike";
        const string ReadyMessage = "pp.ready";
        const string PoseMessage = "pp.pose";
        const string RematchMessage = "pp.rematch";
        const string PauseMessage = "pp.pause";
        const string NameMessage = "pp.name";
        const int MostPeers = 2;
        const float ReopenRetryDelay = 1f;

        [SerializeField] ushort _port = 7777;

        readonly LanDiscovery _discovery = new LanDiscovery();

        NetworkManager _manager;
        UnityTransport _transport;
        bool _leaving;
        ulong? _guest;
        string _reopeningAs;
        float _nextReopenAttempt;

        public bool IsHost => _manager != null && _manager.IsHost;
        public bool IsConnected => _manager != null && _manager.IsListening && (_manager.IsHost ? _manager.ConnectedClientsIds.Count >= MostPeers : _manager.IsConnectedClient);

        public bool PeerIsReady { get; private set; }
        public string RoomName { get; private set; }
        public string Build => Application.version;
        public string PeerName { get; private set; }
        public IReadOnlyList<RoomAnnouncement> Rooms => _discovery.Rooms;

        public event Action RoomsChanged;
        public event Action PeerConnected;
        public event Action PeerReady;
        public event Action PeerNamed;
        public event Action Disconnected;
        public event Action<int> RematchRequested;
        public event Action<bool> PauseRequested;
        public event Action<MatchSnapshot, BallState> StateReceived;
        public event Action<StrikeCommand> StrikeReceived;
        public event Action<PlayerPose> PoseReceived;

        public bool StartHost() => StartHostAs(NewRoomName());

        public void ReopenRoom()
        {
            PeerIsReady = false;
            PeerName = null;
            string name = RoomName ?? NewRoomName();
            if (_manager != null && _manager.IsHost && !_manager.ShutdownInProgress)
            {
                Announce(name);
                return;
            }

            Disconnect(discardQueuedMessages: true);
            RoomName = _reopeningAs = name;
            _nextReopenAttempt = 0f;
        }

        public bool StartClient(string address)
        {
            if (!PrepareSession(address, null)) return false;
            if (!_manager.StartClient()) return false;
            RegisterHandlers();
            RoomName = NameOfTheRoomAt(address);
            return true;
        }

        public void StartSearching() => _discovery.StartSearching();

        public void StopSearching() => _discovery.StopSearching();

        void Awake() => _discovery.RoomsChanged += () => RoomsChanged?.Invoke();

        void Update()
        {
            _discovery.Tick(Time.unscaledTime);
            FinishReopening();
        }

        bool StartHostAs(string name)
        {
            if (!PrepareSession("0.0.0.0", "0.0.0.0")) return false;
            if (!_manager.StartHost()) return false;
            RegisterHandlers();
            Announce(name);
            return true;
        }

        void Announce(string name)
        {
            RoomName = name;
            _discovery.StartAnnouncing(name, _port, Build);
        }

        void FinishReopening()
        {
            if (_reopeningAs == null || Time.unscaledTime < _nextReopenAttempt) return;
            if (_manager != null && (_manager.IsListening || _manager.ShutdownInProgress)) return;
            string name = _reopeningAs;
            if (StartHostAs(name)) return;
            RoomName = _reopeningAs = name;
            _nextReopenAttempt = Time.unscaledTime + ReopenRetryDelay;
        }

        static string NewRoomName() => $"Room {UnityEngine.Random.Range(1000, 10000)}";

        string NameOfTheRoomAt(string address)
        {
            foreach (RoomAnnouncement room in _discovery.Rooms)
            {
                if (room.Address == address) return room.Name;
            }

            return null;
        }

        public void Disconnect() => Disconnect(discardQueuedMessages: false);

        void Disconnect(bool discardQueuedMessages)
        {
            _discovery.StopAnnouncing();
            RoomName = null;
            _reopeningAs = null;
            _guest = null;
            PeerName = null;
            if (_manager == null || !_manager.IsListening) return;
            _leaving = true;
            PeerIsReady = false;
            _manager.Shutdown(discardQueuedMessages);
        }

        public void PublishState(MatchSnapshot snapshot, BallState ball)
        {
            if (!IsHost || !IsConnected) return;
            SendToTheOtherPlayer(StateMessage, NetworkWire.Encode(snapshot, ball), NetworkDelivery.Unreliable);
        }

        public void SendStrike(StrikeCommand strike)
        {
            if (IsHost || !IsConnected) return;
            SendToTheOtherPlayer(StrikeMessage, NetworkWire.Encode(strike), NetworkDelivery.Reliable);
        }

        public void SendPose(PlayerPose pose)
        {
            if (!IsConnected) return;
            SendToTheOtherPlayer(PoseMessage, NetworkWire.Encode(pose), NetworkDelivery.Unreliable);
        }

        void OnDestroy()
        {
            Disconnect();
            _discovery.Close();
            if (_manager != null) Destroy(_manager.gameObject);
        }

        bool PrepareSession(string address, string listenAddress)
        {
            Disconnect();
            EnsureManager();
            if (_manager.ShutdownInProgress) return false;
            _transport.SetConnectionData(address, _port, listenAddress);
            return true;
        }

        void EnsureManager()
        {
            if (_manager != null) return;
            var root = new GameObject("Network");
            _transport = root.AddComponent<UnityTransport>();
            _manager = root.AddComponent<NetworkManager>();
            _manager.NetworkConfig = new NetworkConfig
            {
                NetworkTransport = _transport,
                ConnectionApproval = true,
                ConnectionData = BuildGate.Pass(Build),
                EnableSceneManagement = false,
            };
            _manager.ConnectionApprovalCallback = ApproveConnection;
            _manager.OnClientConnectedCallback += OnClientConnected;
            _manager.OnClientDisconnectCallback += OnClientDisconnected;
            _manager.OnServerStopped += _ => _leaving = false;
            _manager.OnClientStopped += _ => _leaving = false;
        }

        void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved = _manager.ConnectedClientsIds.Count < MostPeers && BuildGate.Admits(Build, request.Payload);
            response.CreatePlayerObject = false;
        }

        void RegisterHandlers()
        {
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(StateMessage, OnStateMessage);
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(StrikeMessage, OnStrikeMessage);
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(ReadyMessage, OnReadyMessage);
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(PoseMessage, OnPoseMessage);
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(RematchMessage, OnRematchMessage);
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(PauseMessage, OnPauseMessage);
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(NameMessage, OnNameMessage);
        }

        void OnClientConnected(ulong clientId)
        {
            if (_manager.IsHost && clientId == NetworkManager.ServerClientId) return;
            if (_manager.IsHost) _guest = clientId;
            _discovery.StopAnnouncing();
            PeerConnected?.Invoke();
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (_leaving) return;
            if (_manager.IsHost)
            {
                if (clientId != _guest) return;
                _guest = null;
            }

            Disconnected?.Invoke();
        }

        void OnStateMessage(ulong sender, FastBufferReader payload)
        {
            payload.ReadValueSafe(out byte[] bytes);
            NetworkWire.Decode(bytes, out MatchSnapshot snapshot, out BallState ball);
            StateReceived?.Invoke(snapshot, ball);
        }

        public void SendReady()
        {
            if (IsHost || !IsConnected) return;
            SendToTheOtherPlayer(ReadyMessage, new byte[0], NetworkDelivery.Reliable);
        }

        public void SendName(string nickname)
        {
            if (!IsConnected) return;
            SendToTheOtherPlayer(NameMessage, NetworkWire.EncodeName(nickname), NetworkDelivery.Reliable);
        }

        void OnNameMessage(ulong sender, FastBufferReader payload)
        {
            payload.ReadValueSafe(out byte[] bytes);
            PeerName = NetworkWire.DecodeName(bytes);
            PeerNamed?.Invoke();
        }

        void OnReadyMessage(ulong sender, FastBufferReader payload)
        {
            PeerIsReady = true;
            PeerReady?.Invoke();
        }

        public void RequestRematch(int finishedMatchNumber)
        {
            if (IsHost || !IsConnected) return;
            SendToTheOtherPlayer(RematchMessage, NetworkWire.EncodeMatchNumber(finishedMatchNumber), NetworkDelivery.Reliable);
        }

        void OnRematchMessage(ulong sender, FastBufferReader payload)
        {
            payload.ReadValueSafe(out byte[] bytes);
            RematchRequested?.Invoke(NetworkWire.DecodeMatchNumber(bytes));
        }

        public void RequestPause(bool paused)
        {
            if (IsHost || !IsConnected) return;
            SendToTheOtherPlayer(PauseMessage, NetworkWire.EncodePause(paused), NetworkDelivery.Reliable);
        }

        void OnPauseMessage(ulong sender, FastBufferReader payload)
        {
            payload.ReadValueSafe(out byte[] bytes);
            PauseRequested?.Invoke(NetworkWire.DecodePause(bytes));
        }

        void OnPoseMessage(ulong sender, FastBufferReader payload)
        {
            payload.ReadValueSafe(out byte[] bytes);
            PoseReceived?.Invoke(NetworkWire.DecodePose(bytes));
        }

        void OnStrikeMessage(ulong sender, FastBufferReader payload)
        {
            payload.ReadValueSafe(out byte[] bytes);
            StrikeReceived?.Invoke(NetworkWire.DecodeStrike(bytes));
        }

        void SendToTheOtherPlayer(string message, byte[] bytes, NetworkDelivery delivery)
        {
            using var writer = new FastBufferWriter(bytes.Length + 8, Unity.Collections.Allocator.Temp);
            writer.WriteValueSafe(bytes);
            if (!IsHost)
            {
                _manager.CustomMessagingManager.SendNamedMessage(message, NetworkManager.ServerClientId, writer, delivery);
                return;
            }

            var clientIds = _manager.ConnectedClientsIds;
            for (var i = 0; i < clientIds.Count; i++)
            {
                if (clientIds[i] != _manager.LocalClientId) _manager.CustomMessagingManager.SendNamedMessage(message, clientIds[i], writer, delivery);
            }
        }
    }
}
