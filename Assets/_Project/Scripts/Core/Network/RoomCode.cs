using System;

namespace PingPong.Core
{
    public static class RoomCode
    {
        public const int Length = 6;

        private const int CombinationCount = 1000000;

        public static string New(Random random) => random.Next(CombinationCount).ToString("D" + Length);
    }
}
