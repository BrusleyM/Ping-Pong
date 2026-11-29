using UnityEngine;

namespace PingPong.Core
{
    public static class ServeIntent
    {
        public static bool IsSwing(Vector3 paddleVelocity, Vector3 towardsOpponent, float minimumSpeed) =>
            Vector3.Dot(paddleVelocity, towardsOpponent.normalized) >= minimumSpeed;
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
