using NUnit.Framework;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Tests
{
    public class NetworkWireTests
    {
        [Test]
        public void APlayerPoseSurvivesTheTripAcrossTheNetwork()
        {
            var player = new PlayerPose(PoseAt(1f), PoseAt(2f), PoseAt(3f), PoseAt(4f));

            var decoded = NetworkWire.DecodePose(NetworkWire.Encode(player));

            Assert.That(decoded.Head, Is.EqualTo(player.Head));
            Assert.That(decoded.LeftHand, Is.EqualTo(player.LeftHand));
            Assert.That(decoded.RightHand, Is.EqualTo(player.RightHand));
            Assert.That(decoded.Paddle, Is.EqualTo(player.Paddle));
        }

        static UnityEngine.Pose PoseAt(float step) =>
            new UnityEngine.Pose(new UnityEngine.Vector3(step, step * 2f, step * 3f), UnityEngine.Quaternion.Euler(step * 10f, step * 20f, step * 30f));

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
        public void APausedMatchSurvivesTheWire()
        {
            var engine = new MatchRulesEngine(MatchRules.Standard);
            engine.StartMatch(Side.Near);
            engine.SetPaused(true);

            NetworkWire.Decode(NetworkWire.Encode(engine.State, default), out MatchSnapshot snapshot, out _);

            Assert.That(snapshot.Paused, Is.True);
        }

        [Test]
        public void AnOfferToPlayAgainSurvivesTheWire()
        {
            var engine = new MatchRulesEngine(MatchRules.Standard);
            var finished = MatchSnapshot.Idle;
            finished.Phase = MatchPhase.GameOver;
            engine.Rebase(finished);
            engine.OfferRematch(Side.Far);

            NetworkWire.Decode(NetworkWire.Encode(engine.State, default), out MatchSnapshot snapshot, out _);

            Assert.That(snapshot.RematchOfferedBy, Is.EqualTo(Side.Far));
        }

        [Test]
        public void ANameArrivesWithoutMarkupAndNoLongerThanANickname()
        {
            string name = NetworkWire.DecodeName(System.Text.Encoding.UTF8.GetBytes("<size=900>Thabo the Great"));

            Assert.That(name, Does.StartWith("size900Tha"));
            Assert.That(name.Length, Is.LessThanOrEqualTo(NicknameRules.MaxLength));
        }

        [Test]
        public void LineBreaksAndInvisibleCharactersAreDroppedFromAName()
        {
            string name = NetworkWire.DecodeName(System.Text.Encoding.UTF8.GetBytes("\\n\nTha\u202Ebo"));

            Assert.That(name, Is.EqualTo("nThabo"));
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

        [Test]
        public void Strike_numbers_survive_the_wire_in_both_directions()
        {
            var strike = NetworkWire.DecodeStrike(NetworkWire.Encode(new StrikeCommand(Side.Near, Vector3.one, Vector3.up, 12)));
            NetworkWire.Decode(NetworkWire.Encode(MatchSnapshot.Idle, new BallState(Vector3.one, Vector3.up, 12)), out _, out var ball);

            Assert.AreEqual(12, strike.Number);
            Assert.AreEqual(12, ball.AnsweredStrike);
        }
    }
}
