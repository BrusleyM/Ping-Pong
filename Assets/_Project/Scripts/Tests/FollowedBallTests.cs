using NUnit.Framework;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class FollowedBallTests
    {
        const float MaxPrediction = 0.1f;
        const float Frame = 1f / 90f;

        readonly TableFrame _table = new TableFrame(Vector3.zero, Vector3.forward, TableFrame.StandardLength, TableFrame.StandardWidth);
        readonly BallFlightModel _model = new BallFlightModel(BallPhysicsSettings.Regulation);
        FollowedBall _ball;

        [SetUp]
        public void FollowABallWithRegulationPhysics() => _ball = new FollowedBall(_model, MaxPrediction, 20f, 0.4f, 1.5f, 0.05f);

        [Test]
        public void TheBallKeepsFlyingBetweenUpdates()
        {
            ReceiveWhereShown(new BallState(Above(0.5f), Vector3.forward * 4f));

            _ball.Advance(_table, Frame);

            Assert.That(_ball.Shown.Position.z, Is.EqualTo(4f * Frame).Within(0.005f));
        }

        [Test]
        public void TheBallStopsPredictingWhenUpdatesStopArriving()
        {
            ReceiveWhereShown(new BallState(Above(0.5f), Vector3.forward * 4f));
            _ball.Advance(_table, MaxPrediction);
            Vector3 limit = _ball.Shown.Position;

            _ball.Advance(_table, 1f);

            Assert.That(_ball.Shown.Position, Is.EqualTo(limit));
        }

        [Test]
        public void ABallWaitingToBeServedDoesNotFall()
        {
            ReceiveWhereShown(new BallState(Above(0.3f), Vector3.zero));

            _ball.Advance(_table, MaxPrediction);

            Assert.That(_ball.Shown.Position, Is.EqualTo(Above(0.3f)));
        }

        [Test]
        public void APredictedBallBouncesOffTheTableInsteadOfSinkingIntoIt()
        {
            ReceiveWhereShown(new BallState(new Vector3(0f, _model.Radius + 0.02f, 0.5f), Vector3.down * 3f));

            _ball.Advance(_table, 0.05f);

            Assert.That(_ball.Shown.Position.y, Is.GreaterThanOrEqualTo(_model.Radius - 0.0001f));
            Assert.That(_ball.Shown.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void ASmallDisagreementWithTheHostIsEasedOutRatherThanJumped()
        {
            ReceiveWhereShown(new BallState(Above(0.5f), Vector3.forward * 4f));

            _ball.Receive(new BallState(Above(0.5f) + Vector3.forward * 0.1f, Vector3.forward * 4f), Above(0.5f));
            float atArrival = _ball.Shown.Position.z;
            _ball.Advance(_table, 1f);

            Assert.That(atArrival, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(_ball.Shown.Position.z, Is.EqualTo(0.1f + 4f * MaxPrediction).Within(0.03f));
        }

        [Test]
        public void A_bounce_the_shown_ball_missed_is_not_replayed_above_the_table()
        {
            ReceiveWhereShown(new BallState(Above(0.3f), new Vector3(0f, -2f, 3f)));

            _ball.Receive(new BallState(Above(0.05f), new Vector3(0f, 1.5f, 3f)), Above(0.25f));

            Assert.That(_ball.Shown.Position.y, Is.EqualTo(Above(0.05f).y).Within(0.001f));
        }

        [Test]
        public void A_host_return_of_a_falling_ball_keeps_its_eased_height()
        {
            ReceiveWhereShown(new BallState(Above(0.3f), new Vector3(0f, -2f, 3f)));

            _ball.Receive(new BallState(Above(0.2f), new Vector3(0f, 1.5f, -3f)), Above(0.3f));

            Assert.That(_ball.Shown.Position.y, Is.EqualTo(Above(0.3f).y).Within(0.001f));
        }

        [Test]
        public void The_answer_to_our_strike_is_eased_in_from_further_than_an_ordinary_update()
        {
            ReceiveWhereShown(new BallState(Above(0.5f), Vector3.forward * 4f));

            _ball.Receive(new BallState(Above(0.5f) + Vector3.forward, Vector3.forward * 4f), Above(0.5f), true);

            Assert.That(_ball.Shown.Position.z, Is.EqualTo(0f).Within(0.0001f));
        }

        [Test]
        public void An_answer_far_from_the_shown_ball_is_shown_at_once()
        {
            ReceiveWhereShown(new BallState(Above(0.5f), Vector3.forward * 4f));

            _ball.Receive(new BallState(Above(0.5f) + Vector3.forward * 2f, Vector3.forward * 4f), Above(0.5f), true);

            Assert.That(_ball.Shown.Position.z, Is.EqualTo(2f).Within(0.0001f));
        }

        [Test]
        public void ALargeJumpByTheHostIsShownAtOnce()
        {
            ReceiveWhereShown(new BallState(Above(0.5f), Vector3.forward * 4f));

            _ball.Receive(new BallState(Above(0.5f) + Vector3.forward, Vector3.forward * 4f), Above(0.5f));

            Assert.That(_ball.Shown.Position.z, Is.EqualTo(1f).Within(0.0001f));
        }

        [Test]
        public void ABallRestingOnTheTableStaysOnTheSurfaceBetweenUpdates()
        {
            ReceiveWhereShown(new BallState(new Vector3(0f, _model.Radius - 0.001f, 0.5f), new Vector3(0f, -0.01f, 0f)));

            _ball.Advance(_table, MaxPrediction);

            Assert.That(_ball.Shown.Position.y, Is.EqualTo(_model.Radius - 0.001f).Within(0.0001f));
        }

        [Test]
        public void ABallRollingSlightlyInsideTheTableIsKeptOnTheSurface()
        {
            ReceiveWhereShown(new BallState(new Vector3(0f, _model.Radius - 0.001f, 0.5f), Vector3.forward));

            _ball.Advance(_table, MaxPrediction);

            Assert.That(_ball.Shown.Position.y, Is.GreaterThanOrEqualTo(_model.Radius - 0.001f));
        }

        void ReceiveWhereShown(BallState state) => _ball.Receive(state, state.Position);

        static Vector3 Above(float height) => new Vector3(0f, height, 0f);
    }
}
