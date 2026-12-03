using NUnit.Framework;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class TableAlignmentTests
    {
        static readonly Vector3 OwnEnd = new Vector3(0f, 0.76f, -1.37f);
        static readonly Vector3 OtherEnd = new Vector3(0f, 0.76f, 1.37f);
        static readonly Pose Rig = new Pose(new Vector3(0.5f, 0f, -2f), Quaternion.Euler(0f, 15f, 0f));

        [Test]
        public void TheMarkedEndsOfTheRealTableLandOnTheEndsOfTheVirtualTable()
        {
            var markedOwn = new Vector3(1.2f, 0.9f, 0.4f);
            var markedOther = markedOwn + Quaternion.Euler(0f, 70f, 0f) * new Vector3(0f, 0f, 2.74f);

            var found = TableAlignment.TryAlign(Rig, markedOwn, markedOther, OwnEnd, OtherEnd, 0.25f, out var aligned);

            Assert.That(found, Is.True);
            AssertSameSpotOnTheFloor(Carried(markedOwn, aligned), OwnEnd);
            AssertSameSpotOnTheFloor(Carried(markedOther, aligned), OtherEnd);
            Assert.That(aligned.position.y, Is.EqualTo(Rig.position.y));
        }

        [Test]
        public void MarksThatAreNotATableLengthApartLeaveThePlayerWhereTheyAre()
        {
            var found = TableAlignment.TryAlign(Rig, Vector3.zero, Vector3.forward, OwnEnd, OtherEnd, 0.25f, out var aligned);

            Assert.That(found, Is.False);
            Assert.That(aligned, Is.EqualTo(Rig));
        }

        static Vector3 Carried(Vector3 point, Pose aligned) =>
            aligned.position + aligned.rotation * Quaternion.Inverse(Rig.rotation) * (point - Rig.position);

        static void AssertSameSpotOnTheFloor(Vector3 actual, Vector3 expected) =>
            Assert.That(new Vector2(actual.x - expected.x, actual.z - expected.z).magnitude, Is.LessThan(0.001f));
    }
}
