using NUnit.Framework;
using PingPong.Core;

namespace PingPong.Tests
{
    public sealed class AIAdaptationTests
    {
        private static readonly AIAdaptation Adaptation = new AIAdaptation
        {
            MaxOffset = 0.5f,
            PointStep = 0.2f,
            ReactionSwing = 0.3f,
            MissSwing = 0.6f,
            SpeedSwing = 0.25f,
        };

        private static readonly AIDifficulty Normal = AIDifficulty.Defaults[1];

        [Test]
        public void ThePlayerWinningAPointRaisesTheAiSkill()
        {
            Assert.That(Adaptation.OffsetAfter(0f, false), Is.EqualTo(0.2f).Within(0.0001f));
        }

        [Test]
        public void TheAiWinningAPointLowersItsOwnSkill()
        {
            Assert.That(Adaptation.OffsetAfter(0f, true), Is.EqualTo(-0.2f).Within(0.0001f));
        }

        [Test]
        public void TheSkillShiftNeverPassesTheConfiguredLimit()
        {
            float offset = 0f;
            for (int point = 0; point < 20; point++) offset = Adaptation.OffsetAfter(offset, false);
            Assert.That(offset, Is.EqualTo(Adaptation.MaxOffset));
            for (int point = 0; point < 40; point++) offset = Adaptation.OffsetAfter(offset, true);
            Assert.That(offset, Is.EqualTo(-Adaptation.MaxOffset));
        }

        [Test]
        public void AZeroShiftLeavesTheLevelUnchanged()
        {
            AIDifficulty shaped = Adaptation.Apply(Normal, 0f);
            Assert.That(shaped.ReactionTime, Is.EqualTo(Normal.ReactionTime));
            Assert.That(shaped.MissChance, Is.EqualTo(Normal.MissChance));
            Assert.That(shaped.MoveSpeed, Is.EqualTo(Normal.MoveSpeed));
        }

        [Test]
        public void APositiveShiftReactsSoonerMissesLessAndMovesFaster()
        {
            AIDifficulty shaped = Adaptation.Apply(Normal, 0.5f);
            Assert.That(shaped.ReactionTime, Is.LessThan(Normal.ReactionTime));
            Assert.That(shaped.MissChance, Is.LessThan(Normal.MissChance));
            Assert.That(shaped.MoveSpeed, Is.GreaterThan(Normal.MoveSpeed));
        }

        [Test]
        public void ANegativeShiftReactsLaterMissesMoreAndMovesSlower()
        {
            AIDifficulty shaped = Adaptation.Apply(Normal, -0.5f);
            Assert.That(shaped.ReactionTime, Is.GreaterThan(Normal.ReactionTime));
            Assert.That(shaped.MissChance, Is.GreaterThan(Normal.MissChance));
            Assert.That(shaped.MoveSpeed, Is.LessThan(Normal.MoveSpeed));
        }

        [Test]
        public void AShiftBeyondTheLimitIsTreatedAsTheLimit()
        {
            Assert.That(Adaptation.Apply(Normal, 9f).ReactionTime, Is.EqualTo(Adaptation.Apply(Normal, Adaptation.MaxOffset).ReactionTime));
        }

        [Test]
        public void AZeroLimitTurnsAdaptationOff()
        {
            AIAdaptation off = Adaptation;
            off.MaxOffset = 0f;
            Assert.That(off.OffsetAfter(0f, false), Is.EqualTo(0f));
            Assert.That(off.Apply(Normal, 1f).MissChance, Is.EqualTo(Normal.MissChance));
        }

        [Test]
        public void MissChanceStaysInsideZeroToOne()
        {
            AIAdaptation wild = Adaptation;
            wild.MissSwing = 1f;
            AIDifficulty hopeless = Normal;
            hopeless.MissChance = 0.9f;
            Assert.That(wild.Apply(hopeless, 0.5f).MissChance, Is.InRange(0f, 1f));
            Assert.That(wild.Apply(hopeless, -0.5f).MissChance, Is.InRange(0f, 1f));
        }

        [Test]
        public void TheShippedTuningKeepsEveryLevelPlayableAtBothLimits()
        {
            AIAdaptation shipped = AIAdaptation.Default;
            foreach (AIDifficulty level in AIDifficulty.Defaults)
            foreach (float offset in new[] { -shipped.MaxOffset, shipped.MaxOffset })
            {
                AIDifficulty shaped = shipped.Apply(level, offset);
                Assert.That(shaped.ReactionTime, Is.GreaterThan(0f));
                Assert.That(shaped.MoveSpeed, Is.GreaterThan(level.MoveSpeed * 0.8f));
                Assert.That(shaped.MoveSpeed, Is.LessThan(level.MoveSpeed * 1.2f));
                Assert.That(shaped.ReactionTime, Is.GreaterThan(level.ReactionTime * 0.8f));
            }
        }

        [Test]
        public void AColdStreakStillHesitatesClearlyAfterThePlayerWinsThreePointsInARow()
        {
            float offset = 0f;
            for (int point = 0; point < AIMomentum.Default.StreakThreshold; point++) offset = AIAdaptation.Default.OffsetAfter(offset, false);
            AIDifficulty cold = AIAdaptation.Default.Apply(AIMomentum.Default.Apply(Normal, -AIMomentum.Default.StreakThreshold), offset);
            Assert.That(cold.ReactionTime, Is.GreaterThan(Normal.ReactionTime * 1.15f));
        }

        [Test]
        public void AHugePaddleSpeedSwingNeverStopsOrReversesThePaddle()
        {
            AIAdaptation wild = Adaptation;
            wild.SpeedSwing = 5f;
            Assert.That(wild.Apply(Normal, -wild.MaxOffset).MoveSpeed, Is.GreaterThan(0f));
        }
    }
}
