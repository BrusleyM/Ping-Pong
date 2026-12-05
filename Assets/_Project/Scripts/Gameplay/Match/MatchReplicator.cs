using System;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Gameplay
{
    public sealed class MatchReplicator : MonoBehaviour
    {
        [SerializeField] MatchController _match;
        [SerializeField] float _ballSendInterval = 1f / 30f;
        [SerializeField] float _strikeAnswerTimeout = 1.5f;
        [SerializeField] float _maxStrikeSpeed = 30f;
        [SerializeField] float _maxBallPrediction = 0.1f;
        [SerializeField] float _ballCorrectionSharpness = 20f;
        [SerializeField] float _ballSnapDistance = 0.4f;
        [SerializeField] float _answeredEaseDistance = 1.5f;
        [SerializeField] float _ballRestSpeed = 0.05f;

        INetworkMatch _network;
        Side _remoteSide;
        float _sinceBallSent;
        StrikeAnswerGate _strikeAnswers;
        int _lastRemoteStrike;
        bool _baselineReceived;
        bool _viewsFromTheOtherEnd;
        int? _announcedMatch;
        StrikeCommand? _strikeHeldByThePause;
        int _heldStrikeMatch;
        FollowedBall _followed;

        public event Action HostMatchStarted;

        void OnValidate() => Validation.Require(_match, "the Match Controller", this);

        void Awake() => enabled = false;

        public void Attach(INetworkMatch network, Side localSide)
        {
            Detach();
            _network = network;
            _remoteSide = localSide.Opponent();
            _baselineReceived = false;
            _viewsFromTheOtherEnd = CourtMirror.SeesTheOtherEnd(network);
            _announcedMatch = null;
            _strikeHeldByThePause = null;
            _strikeAnswers = new StrikeAnswerGate(_strikeAnswerTimeout);
            _lastRemoteStrike = 0;
            _match.IsAuthority = network.IsHost;
            _followed = new FollowedBall(_match.Ball.Model, _maxBallPrediction, _ballCorrectionSharpness, _ballSnapDistance, _answeredEaseDistance, _ballRestSpeed);
            if (network.IsHost) _match.AllowLateReturns(_remoteSide, () => network.LateReturnSeconds);
            else _network.StateReceived += OnStateReceived;
            _network.StrikeReceived += OnStrikeReceived;
            _network.PeerConnected += PublishNow;
            _match.StrikeForwarded += OnStrikeForwarded;
            _match.Changed += PublishNow;
            enabled = true;
        }

        public void Detach()
        {
            if (_network == null) return;
            _network.StateReceived -= OnStateReceived;
            _network.StrikeReceived -= OnStrikeReceived;
            _network.PeerConnected -= PublishNow;
            _match.StrikeForwarded -= OnStrikeForwarded;
            _match.Changed -= PublishNow;
            _network = null;
            enabled = false;
            _followed.Stop();
            _match.Ball.StopFollowing();
            _match.StopAllowingLateReturns();
            _match.IsAuthority = true;
        }

        void OnDestroy() => Detach();

        void Update() => Tick(_network is { IsHost: true } ? Time.unscaledDeltaTime : Time.deltaTime);

        public void Tick(float deltaTime)
        {
            if (_network == null) return;
            if (!_network.IsHost)
            {
                _strikeAnswers.Wait(deltaTime);
                AdvanceFollowedBall(deltaTime);
                return;
            }

            PlayTheHeldStrike();
            _sinceBallSent += deltaTime;
            if (_sinceBallSent >= _ballSendInterval) PublishNow();
        }

        void AdvanceFollowedBall(float deltaTime)
        {
            if (!_followed.IsFollowing) return;
            _followed.Advance(_match.Table.Frame, deltaTime);
            _match.Ball.Follow(_followed.Shown);
        }

        void PublishNow()
        {
            if (_network == null || !_network.IsHost || !_network.IsConnected) return;
            _sinceBallSent = 0f;
            _network.PublishState(_match.Snapshot, _match.Ball.Capture().Answering(_lastRemoteStrike));
        }

        void OnStateReceived(MatchSnapshot snapshot, BallState ball)
        {
            if (_viewsFromTheOtherEnd)
            {
                snapshot = snapshot.WithEndsSwapped();
                ball = CourtMirror.Mirror(ball, _match.Table.Frame);
            }

            Vector3 shownAt = _match.Ball.Body.position;
            if (_baselineReceived) _match.ApplySnapshot(snapshot);
            else _match.RebaseSnapshot(snapshot);
            _baselineReceived = true;
            if (_strikeAnswers.Admits(ball.AnsweredStrike, out bool answersOurStrike))
            {
                _followed.Receive(ball, shownAt, answersOurStrike);
                _match.Ball.Follow(_followed.Shown);
            }

            AnnounceNewHostMatch();
        }

        void AnnounceNewHostMatch()
        {
            MatchSnapshot accepted = _match.Snapshot;
            if (accepted.Phase == MatchPhase.FreePlay || accepted.MatchNumber == _announcedMatch) return;
            _announcedMatch = accepted.MatchNumber;
            HostMatchStarted?.Invoke();
        }

        void OnStrikeReceived(StrikeCommand strike)
        {
            if (_match.IsPaused)
            {
                _strikeHeldByThePause = strike;
                _heldStrikeMatch = _match.Snapshot.MatchNumber;
                return;
            }

            Play(strike);
        }

        void PlayTheHeldStrike()
        {
            if (_match.IsPaused || !(_strikeHeldByThePause is { } strike)) return;
            _strikeHeldByThePause = null;
            if (_heldStrikeMatch == _match.Snapshot.MatchNumber) Play(strike);
            else _lastRemoteStrike = strike.Number;
        }

        void Play(StrikeCommand strike)
        {
            Vector3 velocity = Vector3.ClampMagnitude(strike.Velocity, _maxStrikeSpeed);
            _lastRemoteStrike = strike.Number;
            _match.Strike(_remoteSide, strike.From, velocity);
        }

        void OnStrikeForwarded(StrikeCommand strike)
        {
            _followed.Stop();
            if (_network == null || !_network.IsConnected) return;
            StrikeCommand numbered = strike.Numbered(_strikeAnswers.NumberTheNextStrike());
            _network.SendStrike(_viewsFromTheOtherEnd ? CourtMirror.Mirror(numbered, _match.Table.Frame) : numbered);
        }
    }
}
