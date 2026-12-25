using NUnit.Framework;
using PingPong.Core;

namespace PingPong.Tests
{
    public sealed class AIMomentumTests
    {
        private static readonly AIMomentum Momentum = new AIMomentum
        {
            StreakThreshold = 3,
            HotReactionScale = 0.9f,
            HotMissScale = 0.7f,
            ColdReactionScale = 1.25f,
            ColdMissScale = 10f,
            ReactionJitter = 0.25f,
        };
        private static readonly AIDifficulty Normal = AIDifficulty.Defaults[1];

        [Test]
        public void TheFirstPointWonStartsAWinningStreakOfOne()
        {
            Assert.That(AIMomentum.StreakAfter(0, true), Is.EqualTo(1));
        }

        [Test]
        public void TheFirstPointLostStartsALosingStreakOfOne()
        {
            Assert.That(AIMomentum.StreakAfter(0, false), Is.EqualTo(-1));
        }

        [Test]
        public void ConsecutiveLostPointsDeepenTheColdStreak()
        {
            Assert.That(AIMomentum.StreakAfter(-2, false), Is.EqualTo(-3));
        }

        [Test]
        public void AWonPointAfterALosingRunStartsAWinningStreakOfOne()
        {
            Assert.That(AIMomentum.StreakAfter(-4, true), Is.EqualTo(1));
        }

        [Test]
        public void ALostPointAfterAWinningRunStartsALosingStreakOfOne()
        {
            Assert.That(AIMomentum.StreakAfter(5, false), Is.EqualTo(-1));
        }

        [Test]
        public void ABriefStreakLeavesTheLevelUnchanged()
        {
            Assert.That(Momentum.Apply(Normal, Momentum.StreakThreshold - 1).ReactionTime, Is.EqualTo(Normal.ReactionTime));
            Assert.That(Momentum.Apply(Normal, -(Momentum.StreakThreshold - 1)).MissChance, Is.EqualTo(Normal.MissChance));
        }

        [Test]
        public void AHotStreakReactsSoonerAndMissesLess()
        {
            AIDifficulty hot = Momentum.Apply(Normal, Momentum.StreakThreshold);
            Assert.That(hot.ReactionTime, Is.LessThan(Normal.ReactionTime));
            Assert.That(hot.MissChance, Is.LessThan(Normal.MissChance));
        }

        [Test]
        public void AColdStreakHesitatesAndMissesMore()
        {
            AIDifficulty cold = Momentum.Apply(Normal, -Momentum.StreakThreshold);
            Assert.That(cold.ReactionTime, Is.GreaterThan(Normal.ReactionTime));
            Assert.That(cold.MissChance, Is.GreaterThan(Normal.MissChance));
        }

        [Test]
        public void AZeroThresholdTurnsMomentumOff()
        {
            AIMomentum off = Momentum;
            off.StreakThreshold = 0;
            Assert.That(off.Apply(Normal, 99).ReactionTime, Is.EqualTo(Normal.ReactionTime));
        }

        [Test]
        public void MissChanceNeverExceedsOne()
        {
            AIDifficulty hopeless = Normal;
            hopeless.MissChance = 0.9f;
            Assert.That(Momentum.Apply(hopeless, -Momentum.StreakThreshold).MissChance, Is.EqualTo(1f));
        }

        [Test]
        public void ReactionJitterStaysWithinItsShareOfTheReactionTime()
        {
            Assert.That(Momentum.JitteredReaction(0.2f, 0f), Is.EqualTo(0.2f * (1f - Momentum.ReactionJitter)).Within(0.0001f));
            Assert.That(Momentum.JitteredReaction(0.2f, 1f), Is.EqualTo(0.2f * (1f + Momentum.ReactionJitter)).Within(0.0001f));
            Assert.That(Momentum.JitteredReaction(0.2f, 0.5f), Is.EqualTo(0.2f).Within(0.0001f));
        }
    }
}
