using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PingPong.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class BallContactReportingTests
    {
        GameObject _tableObject, _floor, _ballObject;
        PingPongTable _table;
        BoxCollider _top;
        PingPongBall _ball;
        BallPhysicsProfile _physics;
        readonly List<string> _events = new List<string>();

        [SetUp]
        public void SetUp()
        {
            _events.Clear();
            _tableObject = new GameObject("Table");
            _top = _tableObject.AddComponent<BoxCollider>();
            _top.size = new Vector3(1.525f, 0.05f, 2.74f);
            _table = _tableObject.AddComponent<PingPongTable>();
            SetObject(_table, "_top", _top);
            _floor = new GameObject("Floor", typeof(BoxCollider));

            _physics = ScriptableObject.CreateInstance<BallPhysicsProfile>();
            _ballObject = new GameObject("Ball", typeof(Rigidbody), typeof(SphereCollider));
            _ball = _ballObject.AddComponent<PingPongBall>();
            SetObject(_ball, "_physics", _physics);
            SetObject(_ball, "_table", _table);
            Invoke("Awake");

            _ball.Impact += impact => _events.Add("Impact " + impact.Kind);
            _ball.TableBounce += _ => _events.Add("TableBounce");
            _ball.OtherContact += contact => _events.Add("OtherContact " + contact);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_ballObject);
            Object.DestroyImmediate(_tableObject);
            Object.DestroyImmediate(_floor);
            Object.DestroyImmediate(_physics);
        }

        [Test]
        public void A_hit_on_the_table_edge_reports_only_an_edge_impact()
        {
            Invoke("React", _top, 0f, 3f);
            Assert.That(_events, Is.EqualTo(new[] { "Impact Edge" }));
        }

        [Test]
        public void A_hit_under_the_table_is_not_an_edge()
        {
            Invoke("React", _top, -1f, 3f);
            Assert.That(_events, Is.EqualTo(new[] { "Impact Other" }));
        }

        [Test]
        public void A_bounce_on_the_playing_surface_reports_the_impact_and_the_bounce()
        {
            Invoke("React", _top, 1f, 3f);
            Assert.That(_events, Is.EqualTo(new[] { "Impact Table", "TableBounce" }));
        }

        [Test]
        public void A_floor_contact_still_ends_the_rally()
        {
            Invoke("React", _floor.GetComponent<Collider>(), 1f, 3f);
            Assert.That(_events, Is.EqualTo(new[] { "Impact Other", "OtherContact DeadBall" }));
        }

        [Test]
        public void Launching_the_ball_reports_the_paddle_impact_at_once_with_the_launch_speed()
        {
            float speed = 0f;
            _ball.Impact += impact => speed = impact.Speed;
            Invoke("Launch", Vector3.up, new Vector3(0f, 0f, 6f), true);
            Assert.That(_events, Is.EqualTo(new[] { "Impact Paddle" }));
            Assert.That(speed, Is.EqualTo(6f).Within(1e-4f));
        }

        void Invoke(string method, params object[] arguments) =>
            typeof(PingPongBall).GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_ball, arguments);

        static void SetObject(Object target, string property, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(property).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
