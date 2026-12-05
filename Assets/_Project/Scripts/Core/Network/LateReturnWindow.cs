using System;

namespace PingPong.Core
{
    public static class LateReturnWindow
    {
        public static float Seconds(double roundTrip, float margin, float cap) =>
            (float)Math.Min(Math.Max(roundTrip, 0d) + margin, cap);
    }
}
