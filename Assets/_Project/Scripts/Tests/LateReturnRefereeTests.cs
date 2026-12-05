using NUnit.Framework;
using PingPong.Core;

namespace PingPong.Tests
{
    public sealed class LateReturnRefereeTests
    {
        const float Grace = 0.2f;

        MatchRulesEngine _engine;
        LateReturnReferee _referee;

        [SetUp]
        public void ServeToTheJoiningPlayer()
        {
            _engine = new MatchRulesEngine(MatchRules.Standard);
            _referee = new LateReturnReferee(_engine);
            _referee.WaitFor(Side.Far, () => Grace);
            _engine.StartMatch(Side.Near);
            _referee.RegisterHit(Side.Near, false);
            _referee.RegisterTableBounce(Side.Near, 0f);
            _referee.RegisterTableBounce(Side.Far, 0f);
        }

        [Test]
        public void A_second_bounce_waits_out_the_grace_before_it_scores()
        {
            _referee.RegisterTableBounce(Side.Far, 1f);
            _referee.Tick(1f + Grace * 0.5f);
            Assert.That(_engine.State.PointsPlayed, Is.Zero);

            _referee.Tick(1f + Grace);

            Assert.That(_engine.State.LastPointWinner, Is.EqualTo(Side.Near));
            Assert.That(_engine.State.LastPointReason, Is.EqualTo(PointReason.DoubleBounce));
        }

        [Test]
        public void A_return_arriving_within_the_grace_keeps_the_rally_alive()
        {
            _referee.RegisterTableBounce(Side.Far, 1f);
            _referee.RegisterBallDead(1.05f);

            _referee.RegisterHit(Side.Far, false);
            _referee.Tick(5f);

            Assert.That(_engine.State.PointsPlayed, Is.Zero);
            Assert.That(_engine.State.LastHitter, Is.EqualTo(Side.Far));
        }

        [Test]
        public void A_dead_ball_that_was_never_returned_scores_once_after_the_grace()
        {
            _referee.RegisterBallDead(1f);
            _referee.RegisterBallDead(1.1f);
            _referee.RegisterTableBounce(Side.Near, 1.1f);
            Assert.That(_engine.State.PointsPlayed, Is.Zero);

            _referee.Tick(1f + Grace);
            _referee.Tick(2f);

            Assert.That(_engine.State.PointsPlayed, Is.EqualTo(1));
            Assert.That(_engine.State.LastPointReason, Is.EqualTo(PointReason.NotReturned));
        }

        [Test]
        public void The_waiting_player_cannot_foul_the_ball_while_the_verdict_is_held()
        {
            _referee.RegisterBallDead(1f);

            _referee.RegisterHit(Side.Near, true);

            Assert.That(_referee.Ignores(Side.Near), Is.True);
            Assert.That(_referee.Ignores(Side.Far), Is.False);
            Assert.That(_engine.State.PointsPlayed, Is.Zero);
        }

        [Test]
        public void Without_any_grace_the_point_is_awarded_at_once()
        {
            _referee.WaitFor(Side.Far, () => 0f);

            _referee.RegisterTableBounce(Side.Far, 1f);

            Assert.That(_engine.State.PointsPlayed, Is.EqualTo(1));
        }

        [Test]
        public void A_ball_the_late_player_does_not_have_to_return_is_ruled_at_once()
        {
            _referee.RegisterHit(Side.Far, false);

            _referee.RegisterBallDead(1f);

            Assert.That(_engine.State.PointsPlayed, Is.EqualTo(1));
        }

        [Test]
        public void A_forgotten_verdict_never_scores()
        {
            _referee.RegisterBallDead(1f);

            _referee.Forget();
            _referee.Tick(5f);

            Assert.That(_engine.State.PointsPlayed, Is.Zero);
        }

        [Test]
        public void A_verdict_held_when_the_referee_stops_waiting_never_scores_and_ignores_nobody()
        {
            _referee.RegisterBallDead(1f);

            _referee.StopWaiting();
            _referee.Tick(5f);

            Assert.That(_referee.Ignores(Side.Near), Is.False);
            Assert.That(_engine.State.PointsPlayed, Is.Zero);
        }

        [Test]
        public void A_verdict_held_when_a_new_match_starts_is_dropped()
        {
            _referee.RegisterBallDead(1f);

            _engine.StartMatch(Side.Far);

            Assert.That(_referee.IsHoldingAVerdict, Is.False);
        }

        [TestCase(0d, 0.05f)]
        [TestCase(0.1d, 0.15f)]
        [TestCase(2d, 0.4f)]
        public void The_grace_follows_the_round_trip_up_to_a_limit(double roundTrip, float expected)
        {
            Assert.That(LateReturnWindow.Seconds(roundTrip, 0.05f, 0.4f), Is.EqualTo(expected).Within(1e-5f));
        }
    }
}
