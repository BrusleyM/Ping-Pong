using System;

namespace PingPong.Core
{
    public static class ImpactIntensity
    {
        public static float Of(float speed, float fullStrengthSpeed)
        {
            if (fullStrengthSpeed <= 0f) return speed > 0f ? 1f : 0f;
            return Math.Min(1f, Math.Max(0f, speed / fullStrengthSpeed));
        }
    }
}
