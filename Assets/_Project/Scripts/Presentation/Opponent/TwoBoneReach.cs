using UnityEngine;

namespace PingPong.Presentation
{
    public readonly struct TwoBoneReach
    {
        private const float Slack = 0.0001f;

        public readonly Vector3 Middle;
        public readonly Vector3 End;

        private TwoBoneReach(Vector3 middle, Vector3 end)
        {
            Middle = middle;
            End = end;
        }

        public static TwoBoneReach Solve(Vector3 root, float upperLength, float lowerLength, Vector3 target, Vector3 bendTowards)
        {
            Vector3 toTarget = target - root;
            Vector3 direction = toTarget.sqrMagnitude > Slack * Slack ? toTarget.normalized : Vector3.down;
            float distance = Mathf.Clamp(toTarget.magnitude, Mathf.Abs(upperLength - lowerLength) + Slack, upperLength + lowerLength - Slack);
            float cos = Mathf.Clamp((upperLength * upperLength + distance * distance - lowerLength * lowerLength) / (2f * upperLength * distance), -1f, 1f);
            Vector3 bend = Vector3.ProjectOnPlane(bendTowards, direction);
            if (bend.sqrMagnitude < Slack * Slack) bend = Vector3.ProjectOnPlane(Vector3.forward, direction);
            if (bend.sqrMagnitude < Slack * Slack) bend = Vector3.ProjectOnPlane(Vector3.right, direction);
            Vector3 middle = root + direction * (upperLength * cos) + bend.normalized * (upperLength * Mathf.Sqrt(1f - cos * cos));
            return new TwoBoneReach(middle, root + direction * distance);
        }
    }
}
