using NUnit.Framework;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Tests
{
    public class NetworkWireTests
    {
        [Test]
        public void ASnapshotAndBallSurviveTheWireUnchanged()
        {
            var engine = new MatchRulesEngine(MatchRules.Standard);
            engine.StartMatch(Side.Far);
            engine.RegisterHit(Side.Far, false);
            engine.RegisterTableBounce(Side.Far);
            engine.RegisterNetTouch();
            engine.RegisterTableBounce(Side.Near);
            engine.RegisterBallDead();
            var ball = new BallState(new Vector3(1.5f, 0.9f, -2f), new Vector3(0.1f, -3f, 4.25f));

            NetworkWire.Decode(NetworkWire.Encode(engine.State, ball), out MatchSnapshot snapshot, out BallState decodedBall);

            Assert.That(snapshot, Is.EqualTo(engine.State));
            Assert.That(decodedBall, Is.EqualTo(ball));
        }

        [Test]
        public void AStrikeSurvivesTheWireUnchanged()
        {
            var strike = new StrikeCommand(Side.Far, new Vector3(0.2f, 1f, 1.4f), new Vector3(-1f, 2f, -6f));

            StrikeCommand decoded = NetworkWire.DecodeStrike(NetworkWire.Encode(strike));

            Assert.That(decoded.Player, Is.EqualTo(strike.Player));
            Assert.That(decoded.From, Is.EqualTo(strike.From));
            Assert.That(decoded.Velocity, Is.EqualTo(strike.Velocity));
        }
    }
}
