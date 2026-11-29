using PingPong.Core;
using UnityEngine;

namespace PingPong.Presentation
{
    public static class BodyStance
    {
        private const float ArrivalShare = 0.35f;
        private const float Quickest = 0.03f;

        public static Quaternion Facing(in TableFrame table, Side side) =>
            Quaternion.LookRotation(-table.Forward * side.Sign(), Vector3.up);

        public static float SettleSeconds(float untilContact, float unhurried) =>
            Mathf.Clamp(untilContact * ArrivalShare, Quickest, unhurried);

        public static Vector3 Step(Vector3 feet, Vector3 wanted, float comfortRadius)
        {
            Vector3 gap = wanted - feet;
            float distance = gap.magnitude;
            return distance <= comfortRadius ? feet : wanted - gap * (comfortRadius / distance);
        }

        public static Vector3 FeetFor(in TableFrame table, Side side, Vector3 point, float floorHeight, Vector2 pointFromFeet, float tableClearance)
        {
            Vector3 local = table.ToLocal(point);
            float across = local.x + side.Sign() * pointFromFeet.x;
            float fromNet = Mathf.Max(side.Sign() * local.z + pointFromFeet.y, table.HalfLength + tableClearance);
            Vector3 feet = table.PointOnSide(side, across, fromNet);
            feet.y = floorHeight;
            return feet;
        }
    }
}
