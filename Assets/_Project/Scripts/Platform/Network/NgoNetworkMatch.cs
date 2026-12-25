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
    public sealed class NgoNetworkMatch : PeerNetworkMatch
    {
        const string MessagePrefix = "pp.";
        const float ReopenRetryDelay = 1f;

        [SerializeField] ushort _port = 7777;

        readonly LanDiscovery _discovery = new LanDiscovery();

        NetworkManager _manager;
        UnityTransport _transport;
        bool _leaving;
        ulong? _guest;
        string _reopeningAs;
        float _nextReopenAttempt;

        public override bool PlayersCanPause => true;
        public override float LateReturnSeconds => 0f;
        public override bool IsHost => _manager != null && _manager.IsHost;
        public override bool IsConnected => _manager != null && _manager.IsListening && (_manager.IsHost ? _manager.ConnectedClientsIds.Count >= MostPlayers : _manager.IsConnectedClient);
        public override IReadOnlyList<RoomAnnouncement> Rooms => _discovery.Rooms;

        public override bool StartHost() => StartHostAs(RoomNames.NewPublic(Randomness));

        public override void ReopenRoom()
        {
            ForgetPeer();
            string name = RoomName ?? RoomNames.NewPublic(Randomness);
            if (_manager != null && _manager.IsHost && !_manager.ShutdownInProgress)
            {
                Announce(name);
                return;
            }

            Disconnect(discardQueuedMessages: true);
            RoomName = _reopeningAs = name;
            _nextReopenAttempt = 0f;
        }

        public override bool StartClient(string address)
        {
            if (!PrepareSession(address, null)) return false;
            if (!_manager.StartClient()) return false;
            RegisterHandlers();
            RoomName = NameOfTheRoomAt(address);
            return true;
        }

        public override void StartSearching() => _discovery.StartSearching();

        public override void StopSearching() => _discovery.StopSearching();

        void Awake() => _discovery.RoomsChanged += AnnounceRoomsChanged;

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

        string NameOfTheRoomAt(string address)
        {
            foreach (RoomAnnouncement room in _discovery.Rooms)
            {
                if (room.Address == address) return room.Name;
            }

            return null;
        }

        public override void Disconnect() => Disconnect(discardQueuedMessages: false);

        void Disconnect(bool discardQueuedMessages)
        {
            _discovery.StopAnnouncing();
            RoomName = null;
            _reopeningAs = null;
            _guest = null;
            ForgetPeer();
            if (_manager == null || !_manager.IsListening) return;
            _leaving = true;
            _manager.Shutdown(discardQueuedMessages);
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
            response.Approved = _manager.ConnectedClientsIds.Count < MostPlayers && BuildGate.Admits(Build, request.Payload);
            response.CreatePlayerObject = false;
        }

        void RegisterHandlers()
        {
            foreach (PeerMessage message in (PeerMessage[])Enum.GetValues(typeof(PeerMessage)))
            {
                PeerMessage kind = message;
                _manager.CustomMessagingManager.RegisterNamedMessageHandler(NameOf(kind), (_, payload) =>
                {
                    payload.ReadValueSafe(out byte[] bytes);
                    Receive(kind, bytes);
                });
            }
        }

        static string NameOf(PeerMessage message) => MessagePrefix + message;

        void OnClientConnected(ulong clientId)
        {
            if (_manager.IsHost && clientId == NetworkManager.ServerClientId) return;
            if (_manager.IsHost) _guest = clientId;
            _discovery.StopAnnouncing();
            AnnouncePeerConnected();
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (_leaving) return;
            if (_manager.IsHost)
            {
                if (clientId != _guest) return;
                _guest = null;
            }

            AnnounceDisconnected();
        }

        protected override void Send(PeerMessage message, byte[] payload, bool reliable)
        {
            using var writer = new FastBufferWriter(payload.Length + 8, Unity.Collections.Allocator.Temp);
            writer.WriteValueSafe(payload);
            NetworkDelivery delivery = reliable ? NetworkDelivery.Reliable : NetworkDelivery.Unreliable;
            if (!IsHost)
            {
                _manager.CustomMessagingManager.SendNamedMessage(NameOf(message), NetworkManager.ServerClientId, writer, delivery);
                return;
            }

            var clientIds = _manager.ConnectedClientsIds;
            for (var i = 0; i < clientIds.Count; i++)
            {
                if (clientIds[i] != _manager.LocalClientId) _manager.CustomMessagingManager.SendNamedMessage(NameOf(message), clientIds[i], writer, delivery);
            }
        }
    }
}
