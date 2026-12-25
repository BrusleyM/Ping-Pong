using System;
using PingPong.Core;
using PingPong.Gameplay;

namespace PingPong.Tutorial
{
    public static class TutorialSignalFactory
    {
        public static TutorialSignals Create(PaddleGrip paddle, MatchController match, ButtonFeed continueFeed, ButtonFeed backToMenuFeed, Side localPlayer, int practicePoints)
        {
            return Create(PaddleHoldFeed.Of(paddle), MatchFeed.Of(match), continueFeed, backToMenuFeed, localPlayer, practicePoints);
        }

        public static TutorialSignals Create(PaddleHoldFeed paddle, MatchFeed match, ButtonFeed continueFeed, ButtonFeed backToMenuFeed, Side localPlayer, int practicePoints)
        {
            var serve = ServeLanded(match, localPlayer);
            var returned = ReturnLanded(match, localPlayer);
            return new TutorialSignals(
                Pressed(continueFeed),
                Pressed(backToMenuFeed),
                PaddleHeld(paddle),
                serve,
                returned,
                PracticeFinished(match, practicePoints),
                () =>
                {
                    serve.Observe();
                    returned.Observe();
                },
                () =>
                {
                    serve.StopObserving();
                    returned.StopObserving();
                });
        }

        private static EventCondition Pressed(ButtonFeed feed)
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

        private static RememberedShotCondition ServeLanded(MatchFeed match, Side localPlayer)
        {
            return new RememberedShotCondition(new LocalShotCondition(match, localPlayer, MatchPhase.WaitingForServe, localPlayer, localPlayer.Opponent()));
        }

        private static RememberedShotCondition ReturnLanded(MatchFeed match, Side localPlayer)
        {
            return new RememberedShotCondition(new LocalShotCondition(match, localPlayer, MatchPhase.Rally, localPlayer.Opponent()));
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
