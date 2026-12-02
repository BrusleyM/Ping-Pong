using NUnit.Framework;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class CourtMirrorTests
    {
        static readonly TableFrame Table = new TableFrame(new Vector3(1f, 0.76f, 2f), Vector3.right, 2.74f, 1.525f);

        static MatchSnapshot HostSnapshot => new MatchSnapshot
        {
            Tick = 9,
            Phase = MatchPhase.Rally,
            Server = Side.Far,
            LastHitter = Side.Near,
            Winner = Side.Far,
            LastPointWinner = Side.Far,
            ScoreNear = 1,
            ScoreFar = 4,
            BouncesNear = 1,
            BouncesFar = 0,
        };

        [Test]
        public void TheJoiningPlayerSeesThemselfAsTheNearPlayer()
        {
            MatchSnapshot seen = HostSnapshot.WithEndsSwapped();

            Assert.That(seen.Server, Is.EqualTo(Side.Near));
            Assert.That(seen.LastHitter, Is.EqualTo(Side.Far));
            Assert.That(seen.LastPointWinner, Is.EqualTo(Side.Near));
            Assert.That(seen.Winner, Is.EqualTo(Side.Near));
            Assert.That(seen.ScoreNear, Is.EqualTo(4));
            Assert.That(seen.ScoreFar, Is.EqualTo(1));
            Assert.That(seen.BouncesNear, Is.EqualTo(0));
            Assert.That(seen.BouncesFar, Is.EqualTo(1));
            Assert.That(seen.Tick, Is.EqualTo(9));
        }

        [Test]
        public void MirroringASnapshotTwiceGivesItBack()
        {
            Assert.That(HostSnapshot.WithEndsSwapped().WithEndsSwapped(), Is.EqualTo(HostSnapshot));
        }

        [Test]
        public void ABallOverOneEndIsSeenOverTheOtherEndAtTheSameHeight()
        {
            var ball = new BallState(Table.PointOnSide(Side.Far, 0.3f, 1.2f, 0.25f), Table.DirToWorld(new Vector3(0.5f, 1f, -4f)));

            BallState seen = CourtMirror.Mirror(ball, Table);

            Assert.That(seen.Position, Is.EqualTo(Table.PointOnSide(Side.Near, -0.3f, 1.2f, 0.25f)).Using(NearlyEqual.Instance));
            Assert.That(seen.Velocity, Is.EqualTo(Table.DirToWorld(new Vector3(-0.5f, 1f, 4f))).Using(NearlyEqual.Instance));
        }

        [Test]
        public void AStrikeByTheJoiningPlayerReachesTheHostFromTheFarEndTowardsTheHost()
        {
            var strike = new StrikeCommand(Side.Near, Table.PointOnSide(Side.Near, 0f, 1.5f, 0.2f), Table.Forward * 5f);

            StrikeCommand received = CourtMirror.Mirror(strike, Table);

            Assert.That(received.Player, Is.EqualTo(Side.Far));
            Assert.That(Table.SideOf(received.From), Is.EqualTo(Side.Far));
            Assert.That(received.Velocity, Is.EqualTo(-Table.Forward * 5f).Using(NearlyEqual.Instance));
        }
    }
}
