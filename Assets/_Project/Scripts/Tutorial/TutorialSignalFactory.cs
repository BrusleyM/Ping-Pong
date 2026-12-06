using System;
using PingPong.Core;
using PingPong.Gameplay;

namespace PingPong.Tutorial
{
    public static class TutorialSignalFactory
    {
        public static TutorialSignals Create(PaddleGrip paddle, MatchController match, ContinueFeed continueFeed, Side localPlayer, int practicePoints)
        {
            return Create(PaddleHoldFeed.Of(paddle), MatchFeed.Of(match), continueFeed, localPlayer, practicePoints);
        }

        public static TutorialSignals Create(PaddleHoldFeed paddle, MatchFeed match, ContinueFeed continueFeed, Side localPlayer, int practicePoints)
        {
            return new TutorialSignals(
                Continued(continueFeed),
                PaddleHeld(paddle),
                ServeLanded(match, localPlayer),
                ReturnLanded(match, localPlayer),
                PracticeFinished(match, practicePoints));
        }

        private static EventCondition Continued(ContinueFeed feed)
        {
            return new EventCondition(satisfy =>
            {
                feed.Subscribe(satisfy);
                return () => feed.Unsubscribe(satisfy);
            });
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

        private static LocalShotCondition ServeLanded(MatchFeed match, Side localPlayer)
        {
            return new LocalShotCondition(match, localPlayer, localPlayer, localPlayer.Opponent());
        }

        private static LocalShotCondition ReturnLanded(MatchFeed match, Side localPlayer)
        {
            return new LocalShotCondition(match, localPlayer, localPlayer.Opponent());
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
