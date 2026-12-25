using UnityEngine;

namespace PingPong.Core
{
    public static class CourtMirror
    {
        public static bool SeesTheOtherEnd(INetworkMatch network) => !network.IsHost;

        public static PlayerPose Mirror(PlayerPose player, in TableFrame table) =>
            new PlayerPose(MirrorPose(player.Head, table), MirrorPose(player.LeftHand, table), MirrorPose(player.RightHand, table), MirrorPose(player.Paddle, table));

        static Pose MirrorPose(Pose pose, in TableFrame table) =>
            new Pose(MirrorPoint(pose.position, table), Quaternion.AngleAxis(180f, Vector3.up) * pose.rotation);

        public static BallState Mirror(BallState ball, in TableFrame table) =>
            new BallState(MirrorPoint(ball.Position, table), MirrorDirection(ball.Velocity, table), ball.AnsweredStrike);

        public static StrikeCommand Mirror(StrikeCommand strike, in TableFrame table) =>
            new StrikeCommand(strike.Player.Opponent(), MirrorPoint(strike.From, table), MirrorDirection(strike.Velocity, table), strike.Number);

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
