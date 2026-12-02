using NUnit.Framework;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class RigAlignmentTests
    {
        [TestCase(0f, 0f, 0f, 0f)]
        [TestCase(1.5f, -0.1f, 2f, 90f)]
        [TestCase(-2f, 0.2f, 0.5f, 217f)]
        public void TheSharedAnchorEndsUpAtTheWorldOriginFacingForward(float x, float y, float z, float yaw)
        {
            var anchor = new Vector3(x, y, z);
            var rotation = Quaternion.Euler(0f, yaw, 0f);

            Pose rig = RigAlignment.RigPoseFor(anchor, rotation);

            Assert.That(rig.position + rig.rotation * anchor, Is.EqualTo(Vector3.zero).Using(NearlyEqual.Instance));
            Assert.That(rig.rotation * rotation * Vector3.forward, Is.EqualTo(Vector3.forward).Using(NearlyEqual.Instance));
        }

        [Test]
        public void ATiltedAnchorNeverTiltsThePlayer()
        {
            Pose rig = RigAlignment.RigPoseFor(Vector3.one, Quaternion.Euler(8f, 45f, -6f));

            Assert.That(rig.rotation * Vector3.up, Is.EqualTo(Vector3.up).Using(NearlyEqual.Instance));
        }
    }
}
