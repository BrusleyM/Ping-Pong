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
        public void FollowABallWithRegulationPhysics() => _ball = new FollowedBall(_model, MaxPrediction, 20f, 0.4f);

        [Test]
        public void TheBallKeepsFlyingBetweenUpdates()
        {
            _ball.Receive(new BallState(Above(0.5f), Vector3.forward * 4f));

            _ball.Advance(_table, Frame);

            Assert.That(_ball.Shown.Position.z, Is.EqualTo(4f * Frame).Within(0.005f));
        }

        [Test]
        public void TheBallStopsPredictingWhenUpdatesStopArriving()
        {
            _ball.Receive(new BallState(Above(0.5f), Vector3.forward * 4f));
            _ball.Advance(_table, MaxPrediction);
            Vector3 limit = _ball.Shown.Position;

            _ball.Advance(_table, 1f);

            Assert.That(_ball.Shown.Position, Is.EqualTo(limit));
        }

        [Test]
        public void ABallWaitingToBeServedDoesNotFall()
        {
            _ball.Receive(new BallState(Above(0.3f), Vector3.zero));

            _ball.Advance(_table, MaxPrediction);

            Assert.That(_ball.Shown.Position, Is.EqualTo(Above(0.3f)));
        }

        [Test]
        public void APredictedBallBouncesOffTheTableInsteadOfSinkingIntoIt()
        {
            _ball.Receive(new BallState(new Vector3(0f, _model.Radius + 0.02f, 0.5f), Vector3.down * 3f));

            _ball.Advance(_table, 0.05f);

            Assert.That(_ball.Shown.Position.y, Is.GreaterThanOrEqualTo(_model.Radius - 0.0001f));
            Assert.That(_ball.Shown.Velocity.y, Is.GreaterThan(0f));
        }

        [Test]
        public void ASmallDisagreementWithTheHostIsEasedOutRatherThanJumped()
        {
            _ball.Receive(new BallState(Above(0.5f), Vector3.forward * 4f));

            _ball.Receive(new BallState(Above(0.5f) + Vector3.forward * 0.1f, Vector3.forward * 4f));
            float atArrival = _ball.Shown.Position.z;
            _ball.Advance(_table, 1f);

            Assert.That(atArrival, Is.EqualTo(0f).Within(0.0001f));
            Assert.That(_ball.Shown.Position.z, Is.EqualTo(0.1f + 4f * MaxPrediction).Within(0.03f));
        }

        [Test]
        public void ALargeJumpByTheHostIsShownAtOnce()
        {
            _ball.Receive(new BallState(Above(0.5f), Vector3.forward * 4f));

            _ball.Receive(new BallState(Above(0.5f) + Vector3.forward, Vector3.forward * 4f));

            Assert.That(_ball.Shown.Position.z, Is.EqualTo(1f).Within(0.0001f));
        }

        static Vector3 Above(float height) => new Vector3(0f, height, 0f);
    }
}
