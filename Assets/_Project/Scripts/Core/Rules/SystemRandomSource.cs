using System;

namespace PingPong.Core
{
    public sealed class SystemRandomSource : IRandomSource
    {
        readonly Random _random = new Random();

        public int NextBelow(int exclusiveUpperBound) => _random.Next(exclusiveUpperBound);
    }
}
