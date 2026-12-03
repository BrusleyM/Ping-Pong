using UnityEngine;

namespace PingPong.Core
{
    public static class TableAlignment
    {
        public static bool TryAlign(Pose rig, Vector3 markedOwnEnd, Vector3 markedOtherEnd, Vector3 ownEnd, Vector3 otherEnd, float lengthTolerance, out Pose aligned)
        {
            var marked = Flat(markedOtherEnd - markedOwnEnd);
            var wanted = Flat(otherEnd - ownEnd);
            if (Mathf.Abs(marked.magnitude - wanted.magnitude) > lengthTolerance)
            {
                aligned = rig;
                return false;
            }

            var turn = Quaternion.AngleAxis(Vector3.SignedAngle(marked, wanted, Vector3.up), Vector3.up);
            var position = (ownEnd + otherEnd) * 0.5f + turn * (rig.position - (markedOwnEnd + markedOtherEnd) * 0.5f);
            position.y = rig.position.y;
            aligned = new Pose(position, turn * rig.rotation);
            return true;
        }

        static Vector3 Flat(Vector3 direction) => new Vector3(direction.x, 0f, direction.z);
    }
}
