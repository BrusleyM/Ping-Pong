using System.Reflection;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Gameplay;
using PingPong.Presentation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PingPong.Tests
{
    public sealed class OpponentBodyTests
    {
        private const float Upper = 0.3f;
        private const float Lower = 0.25f;
        private const float Floor = -0.01f;

        private static readonly TableFrame Table = TableFrame.Standard(new Vector3(0f, 0.74f, 1.72f));
        private static readonly BodyStanceTuning Tuning = BodyStanceTuning.Default;

        [Test]
        public void TheArmReachesATargetInRangeWithoutStretchingItsBones()
        {
            var target = new Vector3(0.2f, -0.3f, 0.2f);
            var reach = TwoBoneReach.Solve(Vector3.zero, Upper, Lower, target, Vector3.right);
            Assert.That(Vector3.Distance(reach.End, target), Is.LessThan(0.001f));
            Assert.That(reach.Middle.magnitude, Is.EqualTo(Upper).Within(0.001f));
            Assert.That(Vector3.Distance(reach.Middle, reach.End), Is.EqualTo(Lower).Within(0.001f));
        }

        [Test]
        public void TheElbowBendsTowardsTheRequestedSide()
        {
            var reach = TwoBoneReach.Solve(Vector3.zero, Upper, Lower, new Vector3(0f, -0.4f, 0f), Vector3.right);
            Assert.That(reach.Middle.x, Is.GreaterThan(0.05f));
        }

        [Test]
        public void TheArmPointsAtATargetBeyondItsReach()
        {
            var reach = TwoBoneReach.Solve(Vector3.zero, Upper, Lower, new Vector3(0f, 0f, 3f), Vector3.up);
            Assert.That(reach.End.z, Is.EqualTo(Upper + Lower).Within(0.001f));
            Assert.That(reach.End.x, Is.EqualTo(0f).Within(0.001f));
        }

        [Test]
        public void ATargetOnTheShoulderStillGivesAUsablePose()
        {
            var reach = TwoBoneReach.Solve(Vector3.zero, Upper, Lower, Vector3.zero, Vector3.zero);
            Assert.That(float.IsNaN(reach.Middle.x + reach.End.y), Is.False);
            Assert.That(reach.Middle.magnitude, Is.EqualTo(Upper).Within(0.001f));
        }

        [Test]
        public void AHiddenOpponentStaysHiddenWhenItsAnimationSwitchesTheRendererBackOn()
        {
            var holder = new GameObject("Body");
            var body = holder.AddComponent<OpponentBody>();
            var skin = new GameObject("Skin").AddComponent<MeshRenderer>();
            skin.transform.SetParent(holder.transform);
            var paddle = new GameObject("Paddle").AddComponent<PaddleModel>();
            paddle.transform.SetParent(holder.transform);
            var serialized = new SerializedObject(body);
            var renderers = serialized.FindProperty("_renderers");
            renderers.arraySize = 1;
            renderers.GetArrayElementAtIndex(0).objectReferenceValue = skin;
            serialized.FindProperty("_paddle").objectReferenceValue = paddle;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            try
            {
                typeof(OpponentBody).GetMethod("Show", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(body, new object[] { false });
                skin.enabled = true;

                Assert.That(skin.forceRenderingOff, Is.True);
            }
            finally
            {
                Object.DestroyImmediate(holder);
            }
        }

        [Test]
        public void ASwitchedOffOpponentPlansNoStrike()
        {
            var holder = new GameObject("Opponent");
            var opponent = holder.AddComponent<AIOpponent>();
            opponent.enabled = false;
            Assert.That(opponent.TryGetPlannedStrike(out _, out _, out _), Is.False);
            Object.DestroyImmediate(holder);
        }

        [Test]
        public void TheBodyHurriesMoreAsTheBallGetsCloser()
        {
            Assert.That(BodyStance.SettleSeconds(1f, 0.1f), Is.EqualTo(0.1f).Within(0.001f));
            Assert.That(BodyStance.SettleSeconds(0.2f, 0.1f), Is.EqualTo(0.07f).Within(0.001f));
            Assert.That(BodyStance.SettleSeconds(-1f, 0.1f), Is.EqualTo(0.03f).Within(0.001f));
        }

        [Test]
        public void TheBodyStaysPutWhileThePaddleDriftsWithinItsComfortRadius()
        {
            var feet = new Vector3(1f, 0f, 1f);
            Assert.That(BodyStance.Step(feet, feet + new Vector3(0.1f, 0f, 0f), 0.15f), Is.EqualTo(feet));
        }

        [Test]
        public void TheBodyStepsOnlyAsFarAsItNeedsToWhenThePaddleLeavesTheComfortRadius()
        {
            Vector3 stepped = BodyStance.Step(Vector3.zero, new Vector3(0.5f, 0f, 0f), 0.15f);
            Assert.That(stepped.x, Is.EqualTo(0.35f).Within(0.001f));
        }

        private static readonly PaddleKey Ready = new PaddleKey(new Vector3(0.1f, 1f, 0.4f), Vector3.forward, Vector3.right, 0f);
        private static readonly Vector3 Contact = new Vector3(0.5f, 0.9f, 0.4f);

        private static PaddleKey SampleForehand(float sinceContact) =>
            StrokeTimeline.Sample(Ready, Stroke.Forehand, StrokeTiming.Default, Contact, sinceContact);

        [Test]
        public void TheBladeMeetsTheContactPointExactlyAtTheContactTime()
        {
            Assert.That(Vector3.Distance(SampleForehand(0f).Offset, Contact), Is.LessThan(0.001f));
        }

        [Test]
        public void TheStrokeStartsAndEndsInTheReadyPose()
        {
            Assert.That(Vector3.Distance(SampleForehand(-5f).Offset, Ready.Offset), Is.LessThan(0.001f));
            Assert.That(Vector3.Distance(SampleForehand(5f).Offset, Ready.Offset), Is.LessThan(0.001f));
        }

        [Test]
        public void TheArmDrawsBackBeforeSwingingForwardThroughTheBall()
        {
            StrokeTiming timing = StrokeTiming.Default;
            Assert.That(SampleForehand(-timing.Swing).Offset.z, Is.LessThan(Contact.z));
            Assert.That(SampleForehand(timing.FollowThrough).Offset.y, Is.GreaterThan(Contact.y));
            Assert.That(SampleForehand(timing.FollowThrough).TorsoTurn, Is.LessThan(SampleForehand(-timing.Swing).TorsoTurn));
        }

        [Test]
        public void TheStrokeNeverJumpsBetweenItsPhases()
        {
            Vector3 previous = SampleForehand(-1f).Offset;
            for (float time = -1f; time < 1f; time += 0.005f)
            {
                Vector3 current = SampleForehand(time).Offset;
                Assert.That(Vector3.Distance(current, previous), Is.LessThan(0.05f), $"at {time:F3} s");
                previous = current;
            }
        }

        [TestCase(Side.Near)]
        [TestCase(Side.Far)]
        public void TheBodyStandsSoThePointIsWhereTheStrokeWantsIt(Side side)
        {
            Vector3 point = Table.PointOnSide(side, 0.1f, Table.HalfLength + 0.7f);
            var fromFeet = new Vector2(0.48f, 0.36f);
            Vector3 feet = BodyStance.FeetFor(Table, side, point, Floor, fromFeet, Tuning.TableClearance);
            Vector3 pointFromBody = Quaternion.Inverse(BodyStance.Facing(Table, side)) * (point - feet);
            Assert.That(pointFromBody.x, Is.EqualTo(fromFeet.x).Within(0.001f));
            Assert.That(pointFromBody.z, Is.EqualTo(fromFeet.y).Within(0.001f));
            Assert.That(feet.y, Is.EqualTo(Floor));
        }

        [TestCase(Side.Near)]
        [TestCase(Side.Far)]
        public void TheBodyNeverStepsIntoTheTableForAShortBall(Side side)
        {
            Vector3 point = Table.PointOnSide(side, 0f, 0.2f);
            Vector3 feet = BodyStance.FeetFor(Table, side, point, Floor, Tuning.ReadyFromFeet, Tuning.TableClearance);
            Assert.That(Table.ToLocal(feet).z * side.Sign(), Is.EqualTo(Table.HalfLength + Tuning.TableClearance).Within(0.001f));
        }
    }
}
