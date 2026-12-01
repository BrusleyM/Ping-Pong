using System;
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
        [Tooltip("Optional: the network layer. Assigned = online play can be offered.")]
        [SerializeField] Seam<INetworkMatch> _network;
        [SerializeField] MatchReplicator _replicator;
        [SerializeField] Side _localPlayer = Side.Near;
        [Tooltip("Optional: the physical way to hit the ball. Enabled = physics hits, disabled = scripted hits.")]
        [SerializeField] PhysicsPaddleContacts _physicsPaddle;

        bool _physicsPaddleWasOn;

        public GameMode Mode { get; private set; } = GameMode.Solo;
        public Side LocalPlayer { get => _localPlayer; private set => _localPlayer = value; }
        public Side? LastWinner { get; private set; }
        public int ScoreOf(Side side) => _match.Score(side);
        public AIOpponent AI => _ai;
        public bool PassthroughOn => _passthrough.Value != null && _passthrough.Value.IsOn;
        public string OnlineAddress => _network.IsAssigned ? _network.Value.LocalAddress : null;
        public bool OnlineAvailable => _network.IsAssigned && _replicator != null;

        /// <summary>Raised when the mode or AI level changes.</summary>
        public event Action Changed;

        /// <summary>Raised when the player presses the menu button.</summary>
        public event Action MenuRequested;

        /// <summary>Raised when a game is won, so the menu (with Restart) can come up.</summary>
        public event Action GameEnded;

        /// <summary>Raised when a match starts (or restarts), after the match is set up.</summary>
        public event Action MatchStarted;

        void OnValidate()
        {
            Validation.Seam(_commands, nameof(_commands), this);
            Validation.Seam(_passthrough, nameof(_passthrough), this);
            Validation.Seam(_menuGesture, nameof(_menuGesture), this);
            Validation.Seam(_network, nameof(_network), this);
        }

        void OnEnable()
        {
            if (_ai != null) _ai.LevelChanged += OnLevelChanged;
            _match.GameWon += OnGameWon;
            if (_commands.Value != null) _commands.Value.MenuPerformed += OnMenuPerformed;
            if (_menuGesture.Value != null) _menuGesture.Value.Performed += OnMenuPerformed;
        }

        void OnDisable()
        {
            LeaveOnline();
            if (_ai != null) _ai.LevelChanged -= OnLevelChanged;
            _match.GameWon -= OnGameWon;
            if (_commands.Value != null) _commands.Value.MenuPerformed -= OnMenuPerformed;
            if (_menuGesture.Value != null) _menuGesture.Value.Performed -= OnMenuPerformed;
        }

        void OnMenuPerformed() => MenuRequested?.Invoke();

        void OnGameWon(Side winner)
        {
            LastWinner = winner;
            GameEnded?.Invoke();
        }

        public void StartSolo(int level)
        {
            LeaveOnline();
            Mode = GameMode.Solo;
            if (_ai != null) { _ai.Level = level; _ai.enabled = true; }
            _match.IsAuthority = true;
            _match.StartMatch(_localPlayer, () =>
            {
                Changed?.Invoke();
                MatchStarted?.Invoke();
            });
        }

        public bool HostOnline()
        {
            if (!OnlineAvailable) return false;
            LeaveOnline();
            INetworkMatch network = _network.Value;
            if (!network.StartHost()) return false;
            EnterOnline(Side.Near);
            _replicator.Attach(network, LocalPlayer);
            network.PeerConnected += StartHostedMatch;
            return true;
        }

        public bool JoinOnline(string address)
        {
            if (!OnlineAvailable || address == null) return false;
            LeaveOnline();
            INetworkMatch network = _network.Value;
            if (!network.StartClient(address)) return false;
            EnterOnline(Side.Far);
            _replicator.Attach(network, LocalPlayer);
            return true;
        }

        public void LeaveOnline()
        {
            if (!OnlineAvailable || Mode != GameMode.Online) return;
            INetworkMatch network = _network.Value;
            network.PeerConnected -= StartHostedMatch;
            network.Disconnected -= LeaveOnline;
            _replicator.Detach();
            network.Disconnect();
            Mode = GameMode.Solo;
            LocalPlayer = Side.Near;
            if (_ai != null) _ai.enabled = true;
            if (_physicsPaddle != null) _physicsPaddle.enabled = _physicsPaddleWasOn;
            Changed?.Invoke();
        }

        void EnterOnline(Side localSide)
        {
            Mode = GameMode.Online;
            LocalPlayer = localSide;
            if (_ai != null) _ai.enabled = false;
            _physicsPaddleWasOn = PhysicsHits;
            if (_physicsPaddle != null) _physicsPaddle.enabled = false;
            _network.Value.Disconnected += LeaveOnline;
            Changed?.Invoke();
        }

        void StartHostedMatch()
        {
            _match.StartMatch(LocalPlayer, () =>
            {
                Changed?.Invoke();
                MatchStarted?.Invoke();
            });
        }

        public void Restart()
        {
            if (Mode == GameMode.Solo) StartSolo(_ai != null ? _ai.Level : 0);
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
