using System;
using NUnit.Framework;
using PingPong.Core;

namespace PingPong.Tests
{
    public sealed class FirstServeTossTests
    {
        sealed class FixedRandom : IRandomSource
        {
            readonly int _value;
            public int AskedBound { get; private set; }
            public int Calls { get; private set; }

            public FixedRandom(int value) => _value = value;

            public int NextBelow(int exclusiveUpperBound)
            {
                Calls++;
                AskedBound = exclusiveUpperBound;
                return _value;
            }
        }

        [Test]
        public void The_toss_picks_the_first_player_when_the_random_source_returns_zero()
        {
            var toss = new FirstServeToss(new FixedRandom(0));
            Assert.That(toss.TryDraw(FirstServeToss.Singles, true, out Side winner), Is.True);
            Assert.That(winner, Is.EqualTo(Side.Near));
        }

        [Test]
        public void The_toss_picks_the_second_player_when_the_random_source_returns_one()
        {
            var toss = new FirstServeToss(new FixedRandom(1));
            Assert.That(toss.TryDraw(FirstServeToss.Singles, true, out Side winner), Is.True);
            Assert.That(winner, Is.EqualTo(Side.Far));
        }

        [Test]
        public void The_toss_draws_from_the_whole_list_of_players_so_more_players_can_join_later()
        {
            var random = new FixedRandom(2);
            var toss = new FirstServeToss(random);
            Side[] four = { Side.Near, Side.Far, Side.Far, Side.Near };
            toss.TryDraw(four, true, out Side winner);
            Assert.That(random.AskedBound, Is.EqualTo(4));
            Assert.That(winner, Is.EqualTo(Side.Far));
        }

        [Test]
        public void The_winner_of_the_toss_serves_first_in_the_rules_engine()
        {
            var toss = new FirstServeToss(new FixedRandom(1));
            toss.TryDraw(FirstServeToss.Singles, true, out Side winner);
            var engine = new MatchRulesEngine(MatchRules.Standard);
            engine.StartMatch(winner);
            Assert.That(engine.State.Server, Is.EqualTo(Side.Far));
        }

        [Test]
        public void A_non_authority_does_not_draw_and_leaves_the_random_source_untouched()
        {
            var random = new FixedRandom(1);
            var toss = new FirstServeToss(random);
            Assert.That(toss.TryDraw(FirstServeToss.Singles, false, out Side winner), Is.False);
            Assert.That(winner, Is.EqualTo(Side.None));
            Assert.That(random.Calls, Is.EqualTo(0));
        }

        [Test]
        public void A_toss_without_players_is_rejected()
        {
            var toss = new FirstServeToss(new FixedRandom(0));
            Assert.Throws<ArgumentException>(() => toss.TryDraw(Array.Empty<Side>(), true, out _));
        }
    }
}
