using UnityEngine;

namespace PingPong.Core
{
    public static class RigAlignment
    {
        public static Pose RigPoseFor(Vector3 anchorInTrackingSpace, Quaternion anchorRotationInTrackingSpace)
        {
            Vector3 forward = anchorRotationInTrackingSpace * Vector3.forward;
            float yaw = Mathf.Atan2(forward.x, forward.z) * Mathf.Rad2Deg;
            Quaternion rig = Quaternion.Euler(0f, -yaw, 0f);
            return new Pose(rig * -anchorInTrackingSpace, rig);
        }
    }
}
