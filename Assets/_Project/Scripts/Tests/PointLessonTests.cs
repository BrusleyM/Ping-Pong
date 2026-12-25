using NUnit.Framework;
using PingPong.Core;
using PingPong.Tutorial;

namespace PingPong.Tests
{
    public class PointLessonTests
    {
        private const Side Local = Side.Near;

        [TestCase(PointReason.ServeMissedOwnSide)]
        [TestCase(PointReason.ServeBouncedTwiceOnOwnSide)]
        [TestCase(PointReason.ServeFault)]
        [TestCase(PointReason.BouncedOnOwnSide)]
        [TestCase(PointReason.DoubleBounce)]
        [TestCase(PointReason.DoubleHit)]
        [TestCase(PointReason.Volley)]
        [TestCase(PointReason.Long)]
        [TestCase(PointReason.NotReturned)]
        [TestCase(PointReason.Out)]
        public void Every_reason_has_a_different_lesson_for_winning_and_for_losing_the_point(PointReason reason)
        {
            var won = PointLesson.Explain(Local, Local, reason);
            var lost = PointLesson.Explain(Local, Side.Far, reason);

            Assert.IsNotEmpty(won);
            Assert.IsNotEmpty(lost);
            Assert.AreNotEqual(won, lost);
        }

        [Test]
        public void Losing_a_point_to_a_double_bounce_tells_the_player_to_hit_it_after_one_bounce()
        {
            StringAssert.Contains("after one bounce", PointLesson.Explain(Local, Side.Far, PointReason.DoubleBounce));
        }

        [Test]
        public void Losing_a_point_to_a_volley_tells_the_player_to_let_it_bounce_first()
        {
            StringAssert.Contains("let it bounce first", PointLesson.Explain(Local, Side.Far, PointReason.Volley));
        }
    }
}
