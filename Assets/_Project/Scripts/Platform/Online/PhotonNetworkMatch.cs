using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Photon.Realtime;
using Fusion.Sockets;
using PingPong.Core;
using PingPong.Platform.Network;
using UnityEngine;

namespace PingPong.Platform.Online
{
    public sealed class PhotonNetworkMatch : PeerNetworkMatch, IPrivateRoomHost, IVoiceNetwork, INetworkRunnerCallbacks
    {
        const string BuildProperty = "build";

        [SerializeField] OnlineSettings _settings;

        readonly List<RoomAnnouncement> _rooms = new List<RoomAnnouncement>();

        readonly VoiceControls _voice = new VoiceControls();
        readonly MicrophonePermission _microphone = new MicrophonePermission();

        NetworkRunner _session;
        NetworkRunner _lobby;
        PlayerRef? _guest;
        bool _hosting;
        bool _joinedTheHost;
        bool _reopening;
        string _roomToReopen;
        float _nextReopenAttempt;
        float _nextLatencyReport;

        public VoiceControls Voice => _voice;
        public override bool PlayersCanPause => false;
        public override float LateReturnSeconds => _hosting && IsConnected ? _settings.LateReturnSeconds(_session.GetPlayerRtt(_guest.Value)) : 0f;
        public override bool IsHost => _hosting && (_session != null || _roomToReopen != null);
        public override bool IsConnected => _session != null && (_hosting ? _guest.HasValue : _joinedTheHost);
        public override IReadOnlyList<RoomAnnouncement> Rooms => _rooms;

        static bool HasAppId => PhotonAppSettings.TryGetGlobal(out PhotonAppSettings settings) && !string.IsNullOrEmpty(settings.AppSettings.AppIdFusion);

        public override bool StartHost() => HostRoom(RoomNames.NewPublic(Randomness));

        public bool StartPrivateHost() => HostRoom(RoomCode.New(Randomness));

        bool HostRoom(string room)
        {
            if (!CanGoOnline()) return false;
            Open(room, hosting: true, reopening: false);
            return true;
        }

        public override bool StartClient(string address)
        {
            if (!CanGoOnline() || string.IsNullOrEmpty(address)) return false;
            Open(address, hosting: false, reopening: false);
            return true;
        }

        public override void ReopenRoom()
        {
            ForgetPeer();
            if (_hosting && _session != null) return;
            string room = RoomNames.ForReopening(RoomName, _hosting, Randomness);
            Disconnect();
            _hosting = true;
            RoomName = _roomToReopen = room;
            _nextReopenAttempt = 0f;
        }

        public override void Disconnect()
        {
            NetworkRunner session = _session;
            _session = null;
            _guest = null;
            _hosting = false;
            _joinedTheHost = false;
            _reopening = false;
            _roomToReopen = null;
            RoomName = null;
            ForgetPeer();
            Close(session);
        }

        public override async void StartSearching()
        {
            StopSearching();
            if (!CanGoOnline()) return;
            NetworkRunner lobby = _lobby = CreateRunner("Online Lobby");
            StartGameResult result = await lobby.JoinSessionLobby(SessionLobby.ClientServer, customAppSettings: AppSettingsForTheRegion());
            if (lobby != _lobby || result.Ok) return;
            Debug.LogWarning($"[Online] Could not list rooms: {result.ShutdownReason} {result.ErrorMessage}");
            StopSearching();
        }

        public override void StopSearching()
        {
            NetworkRunner lobby = _lobby;
            _lobby = null;
            _rooms.Clear();
            Close(lobby);
        }

        protected override void Send(PeerMessage message, byte[] payload, bool reliable)
        {
            byte[] frame = PeerFrame.Wrap(message, payload);
            if (!reliable) SessionRelay.RpcDeliverUnreliably(_session, _hosting ? _guest.Value : PlayerRef.None, frame);
            else if (_hosting) _session.SendReliableDataToPlayer(_guest.Value, default, frame);
            else _session.SendReliableDataToServer(default, frame);
        }

        public void Accept(NetworkRunner runner, PlayerRef sender, byte[] frame)
        {
            if (runner != _session || (_hosting && sender != _guest)) return;
            if (PeerFrame.TryUnwrap(frame, out PeerMessage message, out byte[] payload)) Receive(message, payload);
        }

        void Update()
        {
            if (_roomToReopen != null && Time.unscaledTime >= _nextReopenAttempt) Open(_roomToReopen, hosting: true, reopening: true);
            ReportLatency();
        }

        void OnDestroy()
        {
            Disconnect();
            StopSearching();
        }

        bool CanGoOnline()
        {
            if (_settings != null && _settings.SessionPrefab != null && HasAppId) return true;
            Debug.LogError("[Online] Online settings, the session prefab or the Photon Fusion app id are missing.");
            return false;
        }

        async void Open(string room, bool hosting, bool reopening)
        {
            Disconnect();
            _hosting = hosting;
            _reopening = reopening;
            RoomName = room;
            NetworkRunner session = _session = CreateSessionRunner();
            StartGameResult result = await session.StartGame(SessionArguments(room, hosting));
            if (session != _session) return;
            if (result.Ok)
            {
                _reopening = false;
                return;
            }

            Debug.LogWarning($"[Online] Could not {(hosting ? "host" : "join")} {room}: {result.ShutdownReason} {result.ErrorMessage}");
            Lose(session);
        }

        StartGameArgs SessionArguments(string room, bool hosting)
        {
            var arguments = new StartGameArgs
            {
                GameMode = hosting ? GameMode.Host : GameMode.Client,
                SessionName = room,
                CustomPhotonAppSettings = AppSettingsForTheRegion(),
                ConnectionToken = BuildGate.Pass(Build),
                EnableClientSessionCreation = false
            };
            if (!hosting) return arguments;
            arguments.PlayerCount = MostPlayers;
            arguments.IsVisible = !RoomNames.IsPrivate(room);
            arguments.SessionProperties = new Dictionary<string, SessionProperty> { { BuildProperty, Build } };
            return arguments;
        }

        FusionAppSettings AppSettingsForTheRegion()
        {
            FusionAppSettings settings = PhotonAppSettings.Global.AppSettings.GetCopy();
            settings.FixedRegion = _settings.Region;
            return settings;
        }

        NetworkRunner CreateRunner(string label)
        {
            var root = new GameObject(label);
            return Adopt(root, root.AddComponent<NetworkRunner>());
        }

        NetworkRunner CreateSessionRunner()
        {
            if (string.IsNullOrEmpty(PhotonAppSettings.Global.AppSettings.AppIdVoice)) Debug.LogWarning("[Online] The Photon Voice app id is missing, so this match has no voice.");
            _voice.ForgetPeer();
            _microphone.Grant(_voice);
            OnlineVoiceRig rig = Instantiate(_settings.SessionPrefab);
            rig.name = "Online Session";
            NetworkRunner runner = Adopt(rig.gameObject, rig.GetComponent<NetworkRunner>());
            rig.Bind(_voice);
            return runner;
        }

        NetworkRunner Adopt(GameObject root, NetworkRunner runner)
        {
            DontDestroyOnLoad(root);
            root.AddComponent<SessionRelay>().Match = this;
            runner.ProvideInput = false;
            runner.AddCallbacks(this);
            return runner;
        }

        static void Close(NetworkRunner runner)
        {
            if (runner == null) return;
            if (runner.TryGetComponent(out OnlineVoiceRig rig)) rig.Release();
            runner.Shutdown();
        }

        void Lose(NetworkRunner session)
        {
            if (session == null || session != _session) return;
            string room = RoomName;
            _session = null;
            _guest = null;
            _joinedTheHost = false;
            Close(session);
            if (!_reopening)
            {
                AnnounceDisconnected();
                return;
            }

            _roomToReopen = room;
            _nextReopenAttempt = Time.unscaledTime + _settings.ReopenRetrySeconds;
        }

        void ReportLatency()
        {
            if (!IsConnected || Time.unscaledTime < _nextLatencyReport) return;
            _nextLatencyReport = Time.unscaledTime + _settings.LatencyReportSeconds;
            double roundTrip = _session.GetPlayerRtt(_hosting ? _guest.Value : _session.LocalPlayer);
            Debug.Log($"[Online] Round trip {roundTrip * 1000:0} ms, region {_session.SessionInfo.Region}.");
        }

        void INetworkRunnerCallbacks.OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            if (runner != _session || !_hosting || player == runner.LocalPlayer) return;
            _guest = player;
            AnnouncePeerConnected();
        }

        void INetworkRunnerCallbacks.OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            if (runner != _session || !_hosting || player != _guest) return;
            _guest = null;
            AnnounceDisconnected();
        }

        void INetworkRunnerCallbacks.OnConnectedToServer(NetworkRunner runner)
        {
            if (runner != _session || _hosting) return;
            _joinedTheHost = true;
            AnnouncePeerConnected();
        }

        void INetworkRunnerCallbacks.OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
            if (runner == _session && !_guest.HasValue && BuildGate.Admits(Build, token)) request.Accept();
            else request.Refuse();
        }

        void INetworkRunnerCallbacks.OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessions)
        {
            if (runner != _lobby) return;
            _rooms.Clear();
            foreach (SessionInfo session in sessions)
            {
                if (!session.IsOpen || !session.IsVisible || session.PlayerCount >= session.MaxPlayers) continue;
                string build = session.Properties.TryGetValue(BuildProperty, out SessionProperty property) ? (string)property : string.Empty;
                int joinableFirst = BuildGate.Matches(Build, build) ? 0 : _rooms.Count;
                _rooms.Insert(joinableFirst, new RoomAnnouncement(session.Name, session.Name, 0, build));
            }

            AnnounceRoomsChanged();
        }

        void INetworkRunnerCallbacks.OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ReadOnlySpan<byte> data) => Accept(runner, player, data.ToArray());

        void INetworkRunnerCallbacks.OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason) => Lose(runner);

        void INetworkRunnerCallbacks.OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason) => Lose(runner);

        void INetworkRunnerCallbacks.OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            if (runner == _session) Debug.LogWarning($"[Online] The session in {RoomName} ended: {shutdownReason}.");
            Lose(runner);
        }

        void INetworkRunnerCallbacks.OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        void INetworkRunnerCallbacks.OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player) { }
        void INetworkRunnerCallbacks.OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message) { }
        void INetworkRunnerCallbacks.OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress) { }
        void INetworkRunnerCallbacks.OnInput(NetworkRunner runner, NetworkInput input) { }
        void INetworkRunnerCallbacks.OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input) { }
        void INetworkRunnerCallbacks.OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data) { }
        void INetworkRunnerCallbacks.OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken) { }
        void INetworkRunnerCallbacks.OnSceneLoadDone(NetworkRunner runner) { }
        void INetworkRunnerCallbacks.OnSceneLoadStart(NetworkRunner runner) { }
    }
}
