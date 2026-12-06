using System;
using PingPong.Core;
using PingPong.Gameplay;

namespace PingPong.Tutorial
{
    public static class TutorialSignalFactory
    {
        public static TutorialSignals Create(PaddleGrip paddle, MatchController match, Side localPlayer, int practicePoints)
        {
            return Create(PaddleHoldFeed.Of(paddle), MatchFeed.Of(match), localPlayer, practicePoints);
        }

        public static TutorialSignals Create(PaddleHoldFeed paddle, MatchFeed match, Side localPlayer, int practicePoints)
        {
            return new TutorialSignals(
                PaddleHeld(paddle),
                BallHit(match, localPlayer),
                ReturnLanded(match, localPlayer),
                PracticeFinished(match, practicePoints));
        }

        private static EventCondition PaddleHeld(PaddleHoldFeed paddle)
        {
            return new EventCondition(
                satisfy =>
                {
                    Action<Hand> onHeldByChanged = hand =>
                    {
                        if (hand != Hand.None)
                        {
                            satisfy();
                        }
                    };
                    paddle.Subscribe(onHeldByChanged);
                    return () => paddle.Unsubscribe(onHeldByChanged);
                },
                () => paddle.HeldBy() != Hand.None);
        }

        private static EventCondition BallHit(MatchFeed match, Side localPlayer)
        {
            return new EventCondition(satisfy =>
            {
                Action<Side> onPaddleHit = side =>
                {
                    if (side == localPlayer)
                    {
                        satisfy();
                    }
                };
                match.SubscribeToPaddleHit(onPaddleHit);
                return () => match.UnsubscribeFromPaddleHit(onPaddleHit);
            });
        }

        private static EventCondition ReturnLanded(MatchFeed match, Side localPlayer)
        {
            return new EventCondition(satisfy =>
            {
                var struck = false;
                Action<Side> onPaddleHit = side => struck = side == localPlayer;
                Action<Side, PointReason> onPointWon = (winner, reason) => struck = false;
                Action<Side> onTableBounce = side =>
                {
                    if (!struck)
                    {
                        return;
                    }

                    if (side == localPlayer)
                    {
                        struck = false;
                    }
                    else
                    {
                        satisfy();
                    }
                };
                match.SubscribeToPaddleHit(onPaddleHit);
                match.SubscribeToTableBounce(onTableBounce);
                match.SubscribeToPointWon(onPointWon);
                return () =>
                {
                    match.UnsubscribeFromPointWon(onPointWon);
                    match.UnsubscribeFromPaddleHit(onPaddleHit);
                    match.UnsubscribeFromTableBounce(onTableBounce);
                };
            });
        }

        private static EventCondition PracticeFinished(MatchFeed match, int pointsToEnd)
        {
            return new EventCondition(satisfy =>
            {
                var near = 0;
                var far = 0;
                Action<Side, PointReason> onPointWon = (winner, reason) =>
                {
                    if (winner == Side.Near)
                    {
                        near++;
                    }
                    else if (winner == Side.Far)
                    {
                        far++;
                    }

                    if (near >= pointsToEnd || far >= pointsToEnd)
                    {
                        satisfy();
                    }
                };
                match.SubscribeToPointWon(onPointWon);
                return () => match.UnsubscribeFromPointWon(onPointWon);
            });
        }
    }
}
