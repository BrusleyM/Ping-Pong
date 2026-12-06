using System;
using System.Collections.Generic;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Gameplay
{
    public enum GameMode { Solo, Online }

    /// <summary>
    /// Starts and switches game modes. Nothing starts on its own: the player picks a mode in the menu
    /// (<see cref="StartSolo"/>). The menu button only asks for the menu (<see cref="MenuRequested"/>);
    /// presentation decides how to show it.
    /// </summary>
    public sealed class GameModeController : MonoBehaviour
    {
        [SerializeField] MatchController _match;
        [SerializeField] AIOpponent _ai;
        [SerializeField] Seam<IPlayerCommands> _commands;
        [SerializeField] Seam<IPassthrough> _passthrough;
        [Tooltip("Optional: the hand-tracking way to ask for the menu.")]
        [SerializeField] Seam<IMenuGesture> _menuGesture;
        [SerializeField] MatchReplicator _replicator;
        [SerializeField] PlayerPoseReplicator _poses;
        [SerializeField] Side _localPlayer = Side.Near;
        [Tooltip("Optional: the physical way to hit the ball. Enabled = physics hits, disabled = scripted hits.")]
        [SerializeField] PhysicsPaddleContacts _physicsPaddle;

        bool _physicsPaddleWasOn;
        IReadOnlyList<Side> _soloFirstServerCandidates = FirstServeToss.Singles;
        bool _soloSteadyAi;
        readonly FirstServeToss _firstServeToss = new FirstServeToss(new SystemRandomSource());

        public GameMode Mode { get; private set; } = GameMode.Solo;
        public Side LocalPlayer => _localPlayer;
        public Side? LastWinner { get; private set; }
        public bool IsWaitingForAFriend { get; private set; }
        public string OpenRoomName => IsWaitingForAFriend ? AppServices.Network.RoomName : null;
        public int ScoreOf(Side side) => _match.Score(side);
        public AIOpponent AI => _ai;
        public bool PassthroughOn => _passthrough.Value != null && _passthrough.Value.IsOn;
        public bool OnlineAvailable => AppServices.Network != null && _replicator != null;

        /// <summary>Raised when the mode or AI level changes.</summary>
        public event Action Changed;

        public event Action OnlineEnded;
        public event Action<bool> PauseChanged;
        public bool IsPaused => _match.IsPaused;
        public Side RematchOfferedBy => _match.RematchOfferedBy;
        public const string UnnamedFriend = "Opponent";
        public string OpponentNickname =>
            Mode != GameMode.Online ? null : string.IsNullOrEmpty(AppServices.Network.PeerName) ? UnnamedFriend : AppServices.Network.PeerName;
        public event Action RematchOfferChanged;
        public VoiceControls Voice => Mode == GameMode.Online ? (AppServices.Network as IVoiceNetwork)?.Voice : null;
        public event Action VoiceChanged;

        /// <summary>Raised when the player presses the menu button.</summary>
        public event Action MenuRequested;

        public event Action<bool> MenuOpenChanged;
        public bool IsMenuOpen { get; private set; }

        public void SetMenuOpen(bool open)
        {
            if (IsMenuOpen == open) return;
            IsMenuOpen = open;
            MenuOpenChanged?.Invoke(open);
        }

        /// <summary>Raised when a game is won, so the menu (with Restart) can come up.</summary>
        public event Action GameEnded;

        /// <summary>Raised when a match starts (or restarts), after the match is set up.</summary>
        public event Action MatchStarted;

        void OnValidate()
        {
            Validation.Seam(_commands, nameof(_commands), this);
            Validation.Seam(_passthrough, nameof(_passthrough), this);
            Validation.Seam(_menuGesture, nameof(_menuGesture), this);
        }

        void OnEnable()
        {
            if (_ai != null) _ai.LevelChanged += OnLevelChanged;
            _match.GameWon += OnGameWon;
            _match.PauseChanged += ApplyPause;
            _match.RematchOfferChanged += AnnounceRematchOffer;
            if (_commands.Value != null) _commands.Value.MenuPerformed += OnMenuPerformed;
            if (_menuGesture.Value != null) _menuGesture.Value.Performed += OnMenuPerformed;
        }

        void OnDisable()
        {
            LeaveOnline();
            if (_ai != null) _ai.LevelChanged -= OnLevelChanged;
            _match.GameWon -= OnGameWon;
            _match.PauseChanged -= ApplyPause;
            _match.RematchOfferChanged -= AnnounceRematchOffer;
            FreezeGame(false);
            if (_commands.Value != null) _commands.Value.MenuPerformed -= OnMenuPerformed;
            if (_menuGesture.Value != null) _menuGesture.Value.Performed -= OnMenuPerformed;
        }

        void OnMenuPerformed() => MenuRequested?.Invoke();

        public bool CanPause => Mode != GameMode.Online || AppServices.Network.PlayersCanPause;

        public void SetPaused(bool paused)
        {
            if (paused && !CanPause) return;
            if (_match.IsAuthority) _match.SetPaused(paused);
            else AppServices.Network.RequestPause(paused);
        }

        void ApplyPause(bool paused)
        {
            FreezeGame(paused);
            PauseChanged?.Invoke(paused);
        }

        static void FreezeGame(bool frozen)
        {
            Time.timeScale = frozen ? 0f : 1f;
            AudioListener.pause = frozen;
        }

        void AnnounceRematchOffer() => RematchOfferChanged?.Invoke();

        void OnGameWon(Side winner)
        {
            LastWinner = winner;
            GameEnded?.Invoke();
        }

        public void StartSolo(int level, IReadOnlyList<Side> firstServerCandidates = null, bool steadyAi = false)
        {
            _soloFirstServerCandidates = firstServerCandidates ?? FirstServeToss.Singles;
            _soloSteadyAi = steadyAi;
            LeaveOnline();
            Mode = GameMode.Solo;
            if (_ai != null) { _ai.Level = level; _ai.enabled = true; _ai.BeginMatch(steadyAi); }
            _match.IsAuthority = true;
            StartMatchWithToss(_soloFirstServerCandidates);
        }

        void StartMatchWithToss(IReadOnlyList<Side> candidates)
        {
            if (_firstServeToss.TryDraw(candidates, _match.IsAuthority, out Side firstServer))
                _match.StartMatch(firstServer, AnnounceMatchStart);
        }

        void AnnounceMatchStart()
        {
            Changed?.Invoke();
            MatchStarted?.Invoke();
        }

        public bool ContinueOnline(OnlineRole role)
        {
            if (!OnlineAvailable) return false;
            INetworkMatch network = AppServices.Network;
            if (!network.IsConnected)
            {
                network.Disconnect();
                return false;
            }

            LeaveOnline();
            EnterOnline();
            _replicator.Attach(network, LocalPlayer);
            network.SendName(AppServices.Profile.Current?.Nickname);
            if (_poses != null) _poses.Attach(network);
            if (role == OnlineRole.Client)
            {
                _replicator.HostMatchStarted += AnnounceMatchStart;
                network.SendReady();
            }
            else if (network.PeerIsReady) StartHostedMatch();
            else network.PeerReady += StartHostedMatchWhenPeerReady;
            return true;
        }

        public void LeaveOnline()
        {
            if (!OnlineAvailable) return;
            if (IsWaitingForAFriend) StopWaitingForAFriend();
            else if (Mode == GameMode.Online) EndOnlineSession();
            else return;
            AppServices.Network.Disconnect();
        }

        void EndOnlineSession()
        {
            if (Voice != null) Voice.Changed -= AnnounceVoice;
            INetworkMatch network = AppServices.Network;
            network.Disconnected -= OnNetworkLost;
            network.PeerReady -= StartHostedMatchWhenPeerReady;
            network.RematchRequested -= OnRematchRequested;
            network.PauseRequested -= OnPauseRequested;
            network.PeerNamed -= OnPeerNamed;
            _replicator.HostMatchStarted -= AnnounceMatchStart;
            _replicator.Detach();
            if (_poses != null) _poses.Detach();
            Mode = GameMode.Solo;
            if (_physicsPaddle != null) _physicsPaddle.enabled = _physicsPaddleWasOn;
            Changed?.Invoke();
        }

        void WaitForAFriend()
        {
            INetworkMatch network = AppServices.Network;
            IsWaitingForAFriend = true;
            network.PeerReady += WelcomeTheFriend;
            network.Disconnected += ReopenTheRoom;
            network.ReopenRoom();
        }

        void StopWaitingForAFriend()
        {
            INetworkMatch network = AppServices.Network;
            IsWaitingForAFriend = false;
            network.PeerReady -= WelcomeTheFriend;
            network.Disconnected -= ReopenTheRoom;
        }

        void ReopenTheRoom() => AppServices.Network.ReopenRoom();

        void WelcomeTheFriend()
        {
            StopWaitingForAFriend();
            ContinueOnline(OnlineRole.Host);
        }

        void EnterOnline()
        {
            Mode = GameMode.Online;
            if (_ai != null) _ai.enabled = false;
            _physicsPaddleWasOn = PhysicsHits;
            if (_physicsPaddle != null) _physicsPaddle.enabled = false;
            AppServices.Network.Disconnected += OnNetworkLost;
            AppServices.Network.RematchRequested += OnRematchRequested;
            AppServices.Network.PauseRequested += OnPauseRequested;
            AppServices.Network.PeerNamed += OnPeerNamed;
            if (Voice != null) Voice.Changed += AnnounceVoice;
            Changed?.Invoke();
        }

        void AnnounceVoice() => VoiceChanged?.Invoke();

        void OnNetworkLost()
        {
            _match.StopMatch();
            EndOnlineSession();
            WaitForAFriend();
            OnlineEnded?.Invoke();
        }

        void StartHostedMatchWhenPeerReady()
        {
            AppServices.Network.PeerReady -= StartHostedMatchWhenPeerReady;
            StartHostedMatch();
        }

        void StartHostedMatch()
        {
            StartMatchWithToss(FirstServeToss.Singles);
        }

        public void Restart()
        {
            if (Mode == GameMode.Solo) StartSolo(_ai != null ? _ai.Level : 0, _soloFirstServerCandidates, _soloSteadyAi);
            else if (AppServices.Network.IsHost) PlayAgainAs(_localPlayer);
            else AppServices.Network.RequestRematch(_match.Snapshot.MatchNumber);
        }

        void OnPeerNamed() => Changed?.Invoke();

        void OnPauseRequested(bool paused)
        {
            if (AppServices.Network.IsHost && (CanPause || !paused)) _match.SetPaused(paused);
        }

        void OnRematchRequested(int finishedMatchNumber)
        {
            if (finishedMatchNumber == _match.Snapshot.MatchNumber) PlayAgainAs(_localPlayer.Opponent());
        }

        void PlayAgainAs(Side player)
        {
            if (_match.Phase != MatchPhase.GameOver || _match.OfferRematch(player)) RestartHostedMatch();
        }

        void RestartHostedMatch()
        {
            if (AppServices.Network.IsHost && _match.Phase != MatchPhase.FreePlay) StartHostedMatch();
        }

        public bool PhysicsHits => _physicsPaddle != null && _physicsPaddle.enabled;

        /// <summary>Switches between scripted hits and physics hits (for comparing them on the device).</summary>
        public void TogglePhysicsHits()
        {
            if (_physicsPaddle == null) return;
            _physicsPaddle.enabled = !_physicsPaddle.enabled;
            Changed?.Invoke();
        }

        public void TogglePassthrough()
        {
            IPassthrough passthrough = _passthrough.Value;
            if (passthrough == null) return;
            passthrough.Toggle();
            Changed?.Invoke();
        }

        void OnLevelChanged(int level) => Changed?.Invoke();
    }
}
