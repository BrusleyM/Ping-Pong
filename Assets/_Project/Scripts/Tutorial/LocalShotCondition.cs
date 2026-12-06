using System;
using Framework.Sequencing;
using PingPong.Core;

namespace PingPong.Tutorial
{
    public sealed class LocalShotCondition : IStepCondition, IShotMisses
    {
        private readonly MatchFeed _match;
        private readonly Side _localPlayer;
        private readonly MatchPhase _strikePhase;
        private readonly Side[] _bounces;
        private bool _struck;
        private int _bouncesSoFar;

        public LocalShotCondition(MatchFeed match, Side localPlayer, MatchPhase strikePhase, params Side[] bounces)
        {
            _match = match;
            _localPlayer = localPlayer;
            _strikePhase = strikePhase;
            _bounces = bounces;
        }

        public event Action Satisfied;
        public event Action<TableHalf> Missed;

        public void Arm()
        {
            Disarm();
            _struck = false;
            _bouncesSoFar = 0;
            _match.SubscribeToPaddleHit(OnPaddleHit);
            _match.SubscribeToTableBounce(OnTableBounce);
            _match.SubscribeToPointWon(OnPointWon);
            _match.SubscribeToLet(Abandon);
        }

        public void Disarm()
        {
            _match.UnsubscribeFromPaddleHit(OnPaddleHit);
            _match.UnsubscribeFromTableBounce(OnTableBounce);
            _match.UnsubscribeFromPointWon(OnPointWon);
            _match.UnsubscribeFromLet(Abandon);
        }

        private void OnPaddleHit(Side side)
        {
            _struck = side == _localPlayer && _match.Phase() == _strikePhase;
            _bouncesSoFar = 0;
        }

        private void OnTableBounce(Side side)
        {
            if (!_struck)
            {
                return;
            }

            if (side != _bounces[_bouncesSoFar])
            {
                Abandon();
                Missed?.Invoke(HalfOf(side));
                return;
            }

            _bouncesSoFar++;
            if (_bouncesSoFar == _bounces.Length)
            {
                Abandon();
                Satisfied?.Invoke();
            }
        }

        private void OnPointWon(Side winner, PointReason reason)
        {
            var missedTheTarget = _struck && winner != _localPlayer;
            var half = missedTheTarget ? MissedHalf(reason) : TableHalf.Own;
            Abandon();
            if (missedTheTarget)
            {
                Missed?.Invoke(half);
            }
        }

        private TableHalf MissedHalf(PointReason reason)
        {
            switch (reason)
            {
                case PointReason.ServeMissedOwnSide:
                    return TableHalf.Opponent;
                case PointReason.BouncedOnOwnSide:
                case PointReason.ServeBouncedTwiceOnOwnSide:
                case PointReason.DoubleBounce:
                    return TableHalf.Own;
                default:
                    return HalfOf(_bounces[_bouncesSoFar]);
            }
        }

        private void Abandon() => _struck = false;

        private TableHalf HalfOf(Side side) => side == _localPlayer ? TableHalf.Own : TableHalf.Opponent;
    }
}
