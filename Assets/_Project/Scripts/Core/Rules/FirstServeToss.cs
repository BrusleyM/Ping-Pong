using System;
using System.Collections.Generic;

namespace PingPong.Core
{
    public sealed class FirstServeToss
    {
        public static readonly IReadOnlyList<Side> Singles = Array.AsReadOnly(new[] { Side.Near, Side.Far });

        readonly IRandomSource _random;

        public FirstServeToss(IRandomSource random)
        {
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public bool TryDraw(IReadOnlyList<Side> players, bool isAuthority, out Side firstServer)
        {
            if (players == null || players.Count == 0) throw new ArgumentException("A toss needs at least one player.", nameof(players));
            firstServer = Side.None;
            if (!isAuthority) return false;
            int index = _random.NextBelow(players.Count);
            if (index < 0 || index >= players.Count) throw new InvalidOperationException("The random source returned a number outside the list of players.");
            firstServer = players[index];
            return true;
        }
    }
}
