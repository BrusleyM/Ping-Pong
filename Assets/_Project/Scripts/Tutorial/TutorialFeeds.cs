using System;
using PingPong.Core;
using PingPong.Gameplay;

namespace PingPong.Tutorial
{
    public sealed class PaddleHoldFeed
    {
        public PaddleHoldFeed(Func<Hand> heldBy, Action<Action<Hand>> subscribe, Action<Action<Hand>> unsubscribe)
        {
            HeldBy = heldBy;
            Subscribe = subscribe;
            Unsubscribe = unsubscribe;
        }

        public Func<Hand> HeldBy { get; }
        public Action<Action<Hand>> Subscribe { get; }
        public Action<Action<Hand>> Unsubscribe { get; }

        public static PaddleHoldFeed Of(PaddleGrip paddle)
        {
            return new PaddleHoldFeed(
                () => paddle.HeldBy,
                handler => paddle.HeldByChanged += handler,
                handler => paddle.HeldByChanged -= handler);
        }
    }

    public sealed class ButtonFeed
    {
        public ButtonFeed(Action<Action> subscribe, Action<Action> unsubscribe)
        {
            Subscribe = subscribe;
            Unsubscribe = unsubscribe;
        }

        public Action<Action> Subscribe { get; }
        public Action<Action> Unsubscribe { get; }

        public static ButtonFeed ForContinue(TutorialPromptView prompt)
        {
            return new ButtonFeed(
                handler => prompt.ContinuePressed += handler,
                handler => prompt.ContinuePressed -= handler);
        }

        public static ButtonFeed ForBackToMenu(TutorialPromptView prompt)
        {
            return new ButtonFeed(
                handler => prompt.BackToMenuPressed += handler,
                handler => prompt.BackToMenuPressed -= handler);
        }
    }

    public sealed class MatchFeed
    {
        public MatchFeed(
            Action<Action<Side>> subscribeToPaddleHit,
            Action<Action<Side>> unsubscribeFromPaddleHit,
            Action<Action<Side>> subscribeToTableBounce,
            Action<Action<Side>> unsubscribeFromTableBounce,
            Action<Action<Side, PointReason>> subscribeToPointWon,
            Action<Action<Side, PointReason>> unsubscribeFromPointWon,
            Action<Action> subscribeToLet,
            Action<Action> unsubscribeFromLet,
            Func<MatchPhase> phase)
        {
            SubscribeToPaddleHit = subscribeToPaddleHit;
            UnsubscribeFromPaddleHit = unsubscribeFromPaddleHit;
            SubscribeToTableBounce = subscribeToTableBounce;
            UnsubscribeFromTableBounce = unsubscribeFromTableBounce;
            SubscribeToPointWon = subscribeToPointWon;
            UnsubscribeFromPointWon = unsubscribeFromPointWon;
            SubscribeToLet = subscribeToLet;
            UnsubscribeFromLet = unsubscribeFromLet;
            Phase = phase;
        }

        public Action<Action<Side>> SubscribeToPaddleHit { get; }
        public Action<Action<Side>> UnsubscribeFromPaddleHit { get; }
        public Action<Action<Side>> SubscribeToTableBounce { get; }
        public Action<Action<Side>> UnsubscribeFromTableBounce { get; }
        public Action<Action<Side, PointReason>> SubscribeToPointWon { get; }
        public Action<Action<Side, PointReason>> UnsubscribeFromPointWon { get; }
        public Action<Action> SubscribeToLet { get; }
        public Action<Action> UnsubscribeFromLet { get; }
        public Func<MatchPhase> Phase { get; }

        public static MatchFeed Of(MatchController match)
        {
            return new MatchFeed(
                handler => match.PaddleHit += handler,
                handler => match.PaddleHit -= handler,
                handler => match.Ball.TableBounce += handler,
                handler => match.Ball.TableBounce -= handler,
                handler => match.PointWon += handler,
                handler => match.PointWon -= handler,
                handler => match.Let += handler,
                handler => match.Let -= handler,
                () => match.Phase);
        }
    }
}
