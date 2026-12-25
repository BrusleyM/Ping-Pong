using System;
using System.Linq;

namespace PingPong.Core
{
    public static class RoomCode
    {
        public const int Length = 6;

        private const int CombinationCount = 1000000;

        public static bool IsCode(string text) => text != null && text.Length == Length && text.All(char.IsDigit);

        public static string New(Random random) => random.Next(CombinationCount).ToString("D" + Length);
    }
}
