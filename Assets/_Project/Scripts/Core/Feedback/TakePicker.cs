namespace PingPong.Core
{
    public static class TakePicker
    {
        public const int NoTake = -1;

        public static int Next(int takeCount, int previousTake, IRandomSource random)
        {
            if (takeCount <= 0) return NoTake;
            if (takeCount == 1) return 0;
            if (previousTake < 0 || previousTake >= takeCount) return random.NextBelow(takeCount);
            int take = random.NextBelow(takeCount - 1);
            return take >= previousTake ? take + 1 : take;
        }
    }
}
