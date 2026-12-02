using UnityEngine;

namespace PingPong.Core
{
    public readonly struct PlayerPose
    {
        public readonly Pose Head;
        public readonly Pose LeftHand;
        public readonly Pose RightHand;
        public readonly Pose Paddle;

        public PlayerPose(Pose head, Pose leftHand, Pose rightHand, Pose paddle)
        {
            Head = head;
            LeftHand = leftHand;
            RightHand = rightHand;
            Paddle = paddle;
        }
    }
}
