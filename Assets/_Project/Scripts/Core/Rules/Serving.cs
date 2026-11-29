using UnityEngine;

namespace PingPong.Core
{
    public static class ServeIntent
    {
        public static bool IsSwing(Vector3 paddleVelocity, Vector3 towardsOpponent, float minimumSpeed) =>
            Vector3.Dot(paddleVelocity, towardsOpponent.normalized) >= minimumSpeed;
    }

    public enum TouchOutcome { Ignored, Free, Counted }

    public static class PaddleTouch
    {
        public static TouchOutcome Judge(MatchPhase phase, bool canHit, Vector3 paddleVelocity, Vector3 towardsOpponent, float minimumServeSpeed)
        {
            if (phase.AllowsFreeHits()) return TouchOutcome.Free;
            if (!canHit) return TouchOutcome.Ignored;
            if (phase == MatchPhase.WaitingForServe && !ServeIntent.IsSwing(paddleVelocity, towardsOpponent, minimumServeSpeed))
                return TouchOutcome.Ignored;
            return TouchOutcome.Counted;
        }
    }

    public struct ServeOpening
    {
        private bool _open;

        public bool IsOpen => _open;

        public bool Opens(MatchPhase phase, bool serveHeld)
        {
            bool open = phase == MatchPhase.WaitingForServe && !serveHeld;
            bool opened = open && !_open;
            _open = open;
            return opened;
        }
    }
}
