using System;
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
        const int MostPeers = 2;

        [SerializeField] ushort _port = 7777;

        NetworkManager _manager;
        UnityTransport _transport;
        bool _leaving;

        public bool IsHost => _manager != null && _manager.IsHost;
        public bool IsConnected => _manager != null && _manager.IsListening && (_manager.IsHost ? _manager.ConnectedClientsIds.Count >= MostPeers : _manager.IsConnectedClient);

        public string LocalAddress => FindLocalAddress();

        public event Action PeerConnected;
        public event Action Disconnected;
        public event Action<MatchSnapshot, BallState> StateReceived;
        public event Action<StrikeCommand> StrikeReceived;

        public bool StartHost()
        {
            if (!PrepareSession("0.0.0.0", "0.0.0.0")) return false;
            if (!_manager.StartHost()) return false;
            RegisterHandlers();
            return true;
        }

        public bool StartClient(string address)
        {
            if (!PrepareSession(address, null)) return false;
            if (!_manager.StartClient()) return false;
            RegisterHandlers();
            return true;
        }

        public void Disconnect()
        {
            if (_manager == null || !_manager.IsListening) return;
            _leaving = true;
            _manager.Shutdown();
            _leaving = false;
        }

        public void PublishState(MatchSnapshot snapshot, BallState ball)
        {
            if (!IsHost || !IsConnected) return;
            WriteAndSend(NetworkWire.Encode(snapshot, ball), writer => _manager.CustomMessagingManager.SendNamedMessageToAll(StateMessage, writer, NetworkDelivery.Unreliable));
        }

        public void SendStrike(StrikeCommand strike)
        {
            if (IsHost || !IsConnected) return;
            WriteAndSend(NetworkWire.Encode(strike), writer => _manager.CustomMessagingManager.SendNamedMessage(StrikeMessage, NetworkManager.ServerClientId, writer, NetworkDelivery.Reliable));
        }

        void OnDestroy()
        {
            Disconnect();
            if (_manager != null) Destroy(_manager.gameObject);
        }

        static string FindLocalAddress()
        {
            try
            {
                using var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp);
                socket.Connect("192.0.2.1", 65530);
                return (socket.LocalEndPoint as IPEndPoint)?.Address.ToString();
            }
            catch (SocketException)
            {
                return null;
            }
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
                EnableSceneManagement = false,
            };
            _manager.ConnectionApprovalCallback = ApproveConnection;
            _manager.OnClientConnectedCallback += OnClientConnected;
            _manager.OnClientDisconnectCallback += OnClientDisconnected;
        }

        void ApproveConnection(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.Approved = _manager.ConnectedClientsIds.Count < MostPeers;
            response.CreatePlayerObject = false;
        }

        void RegisterHandlers()
        {
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(StateMessage, OnStateMessage);
            _manager.CustomMessagingManager.RegisterNamedMessageHandler(StrikeMessage, OnStrikeMessage);
        }

        void OnClientConnected(ulong clientId)
        {
            if (_manager.IsHost && clientId == NetworkManager.ServerClientId) return;
            PeerConnected?.Invoke();
        }

        void OnClientDisconnected(ulong clientId)
        {
            if (_leaving) return;
            if (_manager.IsHost && clientId == NetworkManager.ServerClientId) return;
            Disconnected?.Invoke();
        }

        void OnStateMessage(ulong sender, FastBufferReader payload)
        {
            payload.ReadValueSafe(out byte[] bytes);
            NetworkWire.Decode(bytes, out MatchSnapshot snapshot, out BallState ball);
            StateReceived?.Invoke(snapshot, ball);
        }

        void OnStrikeMessage(ulong sender, FastBufferReader payload)
        {
            payload.ReadValueSafe(out byte[] bytes);
            StrikeReceived?.Invoke(NetworkWire.DecodeStrike(bytes));
        }

        static void WriteAndSend(byte[] bytes, Action<FastBufferWriter> send)
        {
            using var writer = new FastBufferWriter(bytes.Length + 8, Unity.Collections.Allocator.Temp);
            writer.WriteValueSafe(bytes);
            send(writer);
        }
    }
}
