using PingPong.Core;
using UnityEngine;

namespace PingPong.Gameplay
{
    public sealed class MatchReplicator : MonoBehaviour
    {
        [SerializeField] MatchController _match;
        [SerializeField] float _ballSendInterval = 1f / 30f;
        [SerializeField] float _ballFollowPauseAfterStrike = 0.15f;
        [SerializeField] float _maxStrikeSpeed = 30f;

        INetworkMatch _network;
        Side _remoteSide;
        float _sinceBallSent;
        float _followBallAfter;
        bool _baselineReceived;

        void OnValidate() => Validation.Require(_match, "the Match Controller", this);

        void Awake() => enabled = false;

        public void Attach(INetworkMatch network, Side localSide)
        {
            Detach();
            _network = network;
            _remoteSide = localSide.Opponent();
            _baselineReceived = false;
            _match.IsAuthority = network.IsHost;
            _network.StateReceived += OnStateReceived;
            _network.StrikeReceived += OnStrikeReceived;
            _network.PeerConnected += PublishNow;
            _match.StrikeForwarded += OnStrikeForwarded;
            _match.Changed += PublishNow;
            enabled = network.IsHost;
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
            _match.IsAuthority = true;
        }

        void OnDestroy() => Detach();

        void Update()
        {
            _sinceBallSent += Time.deltaTime;
            if (_sinceBallSent >= _ballSendInterval) PublishNow();
        }

        void PublishNow()
        {
            if (_network == null || !_network.IsHost || !_network.IsConnected) return;
            _sinceBallSent = 0f;
            _network.PublishState(_match.Snapshot, _match.Ball.Capture());
        }

        void OnStateReceived(MatchSnapshot snapshot, BallState ball)
        {
            if (_baselineReceived) _match.ApplySnapshot(snapshot);
            else _match.RebaseSnapshot(snapshot);
            _baselineReceived = true;
            if (Time.time >= _followBallAfter) _match.Ball.Follow(ball);
        }

        void OnStrikeReceived(StrikeCommand strike)
        {
            Vector3 velocity = Vector3.ClampMagnitude(strike.Velocity, _maxStrikeSpeed);
            _match.Strike(_remoteSide, strike.From, velocity);
        }

        void OnStrikeForwarded(StrikeCommand strike)
        {
            _followBallAfter = Time.time + _ballFollowPauseAfterStrike;
            if (_network != null && _network.IsConnected) _network.SendStrike(strike);
        }
    }
}
