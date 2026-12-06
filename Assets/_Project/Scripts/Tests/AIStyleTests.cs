using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class AIStyleTests
    {
        private static AIStyle Named(string name) => AIStyle.Defaults.Single(style => style.Name == name);

        private static readonly AIDifficulty Normal = AIDifficulty.Defaults[1];

        [Test]
        public void TheAllRounderLeavesTheDifficultyLevelUnchanged()
        {
            AIDifficulty shaped = Named("All-Rounder").Shape(Normal);
            Assert.That(shaped.ReactionTime, Is.EqualTo(Normal.ReactionTime));
            Assert.That(shaped.MoveSpeed, Is.EqualTo(Normal.MoveSpeed));
            Assert.That(shaped.ShotSpeed, Is.EqualTo(Normal.ShotSpeed));
            Assert.That(shaped.Depth, Is.EqualTo(Normal.Depth));
            Assert.That(shaped.MissChance, Is.EqualTo(Normal.MissChance));
        }

        [Test]
        public void TheAttackerHitsFasterAndDeeperThanTheDefender()
        {
            AIDifficulty attacker = Named("Attacker").Shape(Normal);
            AIDifficulty defender = Named("Defender").Shape(Normal);
            Assert.That(attacker.ShotSpeed.y, Is.GreaterThan(defender.ShotSpeed.y));
            Assert.That(attacker.Depth.x, Is.GreaterThan(defender.Depth.x));
            Assert.That(attacker.MissChance, Is.GreaterThan(defender.MissChance));
        }

        [Test]
        public void TheTricksterAimsShorterThanTheLevelAlone()
        {
            Assert.That(Named("Trickster").Shape(Normal).Depth.x, Is.LessThan(Normal.Depth.x));
        }

        [Test]
        public void ShapedDepthAndMissChanceStayInsideZeroToOne()
        {
            var extreme = new AIStyle { ReactionScale = 1f, MoveSpeedScale = 1f, ShotSpeedScale = 1f, AimErrorScale = 1f, MissChanceScale = 100f, DepthShift = new Vector2(-5f, 5f), AcrossScale = 1f };
            AIDifficulty shaped = extreme.Shape(Normal);
            Assert.That(shaped.Depth, Is.EqualTo(new Vector2(0f, 1f)));
            Assert.That(shaped.MissChance, Is.EqualTo(1f));
        }

        [Test]
        public void ShapingKeepsTheLevelName()
        {
            Assert.That(Named("Defender").Shape(Normal).Name, Is.EqualTo(Normal.Name));
        }

        [Test]
        public void TheDefaultStylesHaveDistinctNames()
        {
            Assert.That(AIStyle.Defaults.Select(style => style.Name).Distinct().Count(), Is.EqualTo(AIStyle.Defaults.Length));
        }

        [Test]
        public void TheNextStyleIsNeverTheOneJustPlayed()
        {
            for (int previous = 0; previous < 4; previous++)
            for (int step = 0; step <= 100; step++)
                Assert.That(AIStyle.NextIndex(4, previous, step / 100f), Is.Not.EqualTo(previous));
        }

        [Test]
        public void EveryOtherStyleCanFollowTheOneJustPlayed()
        {
            var reachable = new HashSet<int>();
            for (int step = 0; step <= 100; step++) reachable.Add(AIStyle.NextIndex(4, 2, step / 100f));
            Assert.That(reachable, Is.EquivalentTo(new[] { 0, 1, 3 }));
        }

        [Test]
        public void TheFirstStyleOfASessionCanBeAnyOfThem()
        {
            var reachable = new HashSet<int>();
            for (int step = 0; step <= 100; step++) reachable.Add(AIStyle.NextIndex(4, -1, step / 100f));
            Assert.That(reachable, Is.EquivalentTo(new[] { 0, 1, 2, 3 }));
        }

        [Test]
        public void ARollOfExactlyOneStillGivesAValidDifferentStyle()
        {
            Assert.That(AIStyle.NextIndex(4, 2, 1f), Is.EqualTo(3));
            Assert.That(AIStyle.NextIndex(4, -1, 1f), Is.EqualTo(3));
        }

        [Test]
        public void ARollOutsideZeroToOneOrNotANumberStaysInsideTheStyleList()
        {
            foreach (float unit in new[] { -0.5f, 1.5f, float.NaN })
            foreach (int previous in new[] { -1, 0, 3, 7 })
                Assert.That(AIStyle.NextIndex(4, previous, unit), Is.InRange(0, 3));
        }

        [Test]
        public void AStalePreviousIndexFromALongerStyleListIsIgnored()
        {
            Assert.That(AIStyle.NextIndex(3, 5, 0.5f), Is.InRange(0, 2));
        }

        [Test]
        public void AProfileWithOneStyleAlwaysPicksIt()
        {
            Assert.That(AIStyle.NextIndex(1, 0, 0.9f), Is.EqualTo(0));
        }
    }
}
