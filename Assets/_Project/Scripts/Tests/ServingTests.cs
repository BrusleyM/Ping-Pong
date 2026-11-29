using NUnit.Framework;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class ServingTests
    {
        [Test]
        public void APaddleSwungTowardsTheOpponentServes()
        {
            Assert.That(ServeIntent.IsSwing(new Vector3(0f, -1f, 1.5f), Vector3.forward, 0.8f), Is.True);
        }

        [TestCase(0f, 0f, 0.3f)]
        [TestCase(2f, 0f, 0f)]
        [TestCase(0f, -2f, 0.1f)]
        [TestCase(0f, 0f, -2f)]
        public void ADriftingSidewaysDroppingOrBackwardPaddleDoesNotServe(float x, float y, float z)
        {
            Assert.That(ServeIntent.IsSwing(new Vector3(x, y, z), Vector3.forward, 0.8f), Is.False);
        }

        [Test]
        public void TheFarPlayerServesByMovingTheOtherWay()
        {
            Assert.That(ServeIntent.IsSwing(new Vector3(0f, 0f, -1.5f), Vector3.back, 0.8f), Is.True);
        }

        [Test]
        public void TheServeOpensOnceEvenIfTheBallIsPlacedAgain()
        {
            var opening = new ServeOpening();
            Assert.That(opening.Opens(MatchPhase.WaitingForServe, false), Is.True);
            Assert.That(opening.Opens(MatchPhase.WaitingForServe, false), Is.False);
            Assert.That(opening.Opens(MatchPhase.Rally, false), Is.False);
            Assert.That(opening.Opens(MatchPhase.WaitingForServe, false), Is.True);
        }

        [Test]
        public void AHeldServeOpensOnlyWhenItIsReleased()
        {
            var opening = new ServeOpening();
            Assert.That(opening.Opens(MatchPhase.WaitingForServe, true), Is.False);
            Assert.That(opening.IsOpen, Is.False);
            Assert.That(opening.Opens(MatchPhase.WaitingForServe, false), Is.True);
        }
    }
}
