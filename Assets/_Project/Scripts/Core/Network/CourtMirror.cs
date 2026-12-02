using UnityEngine;

namespace PingPong.Core
{
    public static class CourtMirror
    {
        public static BallState Mirror(BallState ball, in TableFrame table) =>
            new BallState(MirrorPoint(ball.Position, table), MirrorDirection(ball.Velocity, table));

        public static StrikeCommand Mirror(StrikeCommand strike, in TableFrame table) =>
            new StrikeCommand(strike.Player.Opponent(), MirrorPoint(strike.From, table), MirrorDirection(strike.Velocity, table));

        static Vector3 MirrorPoint(Vector3 world, in TableFrame table)
        {
            Vector3 local = table.ToLocal(world);
            return table.ToWorld(new Vector3(-local.x, local.y, -local.z));
        }

        static Vector3 MirrorDirection(Vector3 direction, in TableFrame table)
        {
            Vector3 local = table.DirToLocal(direction);
            return table.DirToWorld(new Vector3(-local.x, local.y, -local.z));
        }
    }
}
