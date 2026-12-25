using NUnit.Framework;
using PingPong.Core;

namespace PingPong.Tests
{
    public sealed class ImpactFeedbackTests
    {
        sealed class ScriptedRandom : IRandomSource
        {
            readonly int _value;
            public ScriptedRandom(int value) => _value = value;
            public int NextBelow(int exclusiveUpperBound) => System.Math.Min(_value, exclusiveUpperBound - 1);
        }

        [TestCase(0f, ImpactLayer.Soft)]
        [TestCase(2.49f, ImpactLayer.Soft)]
        [TestCase(2.5f, ImpactLayer.Medium)]
        [TestCase(4.99f, ImpactLayer.Medium)]
        [TestCase(5f, ImpactLayer.Hard)]
        public void The_layer_follows_the_impact_speed(float speed, ImpactLayer expected) =>
            Assert.That(ImpactLayers.For(speed, 2.5f, 5f), Is.EqualTo(expected));

        [TestCase(-1f, 0f)]
        [TestCase(0f, 0f)]
        [TestCase(4f, 0.5f)]
        [TestCase(8f, 1f)]
        [TestCase(30f, 1f)]
        public void The_intensity_stays_between_zero_and_one(float speed, float expected) =>
            Assert.That(ImpactIntensity.Of(speed, 8f), Is.EqualTo(expected).Within(1e-5f));

        [Test]
        public void No_take_is_picked_when_there_are_none() =>
            Assert.That(TakePicker.Next(0, TakePicker.NoTake, new ScriptedRandom(0)), Is.EqualTo(TakePicker.NoTake));

        [Test]
        public void A_single_take_is_always_picked() =>
            Assert.That(TakePicker.Next(1, 0, new ScriptedRandom(0)), Is.EqualTo(0));

        [Test]
        public void The_previous_take_is_never_picked_again_straight_away()
        {
            for (int count = 2; count <= 4; count++)
            for (int previous = 0; previous < count; previous++)
            for (int roll = 0; roll < count; roll++)
            {
                int take = TakePicker.Next(count, previous, new ScriptedRandom(roll));
                Assert.That(take, Is.Not.EqualTo(previous).And.InRange(0, count - 1));
            }
        }

        [TestCase(1f, TableSurface.PlayingSurface)]
        [TestCase(0.5f, TableSurface.PlayingSurface)]
        [TestCase(0f, TableSurface.Edge)]
        [TestCase(-0.49f, TableSurface.Edge)]
        [TestCase(-1f, TableSurface.Underside)]
        public void The_contact_normal_tells_which_part_of_the_table_was_hit(float normalY, TableSurface expected) =>
            Assert.That(TableSurfaces.Of(normalY), Is.EqualTo(expected));
    }
}
