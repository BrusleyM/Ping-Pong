using System;

namespace PingPong.Core
{
    public static class RoomNames
    {
        public static string NewPublic(Random random) => "Room " + random.Next(1000, 10000);

        public static bool IsPrivate(string name) => RoomCode.IsCode(name);

        public static string ForReopening(string previous, bool wasHosting, Random random)
        {
            if (wasHosting && previous != null)
            {
                return previous;
            }

            return IsPrivate(previous) ? RoomCode.New(random) : NewPublic(random);
        }
    }
}
