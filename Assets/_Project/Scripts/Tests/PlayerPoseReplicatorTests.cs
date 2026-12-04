using System.Collections.Generic;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class PlayerPoseReplicatorTests
    {
        const string MatchPrefab = "Assets/_Project/Prefabs/Match.prefab";

        GameObject _tableObject;
        GameObject _matchObject;
        GameObject _playerObject;
        MatchController _match;
        PlayerPoseReplicator _poses;
        FakeNetwork _network;

        [SetUp]
        public void BuildAPlayerBesideATable()
        {
            _tableObject = new GameObject("Table");
            var top = _tableObject.AddComponent<BoxCollider>();
            top.size = new Vector3(TableFrame.StandardWidth, 0.02f, TableFrame.StandardLength);
            Wire(_tableObject.AddComponent<PingPongTable>(), "_top", top);
            _matchObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MatchPrefab));
            _match = _matchObject.GetComponent<MatchController>();
            Wire(_match.Ball, "_table", _tableObject.GetComponent<PingPongTable>());
            _playerObject = new GameObject("Player");
            _poses = _playerObject.AddComponent<PlayerPoseReplicator>();
            Wire(_poses, "_match", _match);
            var step = 0;
            foreach (var part in new[] { "_head", "_leftHand", "_rightHand", "_paddle" })
            {
                var source = new GameObject(part).transform;
                source.SetParent(_playerObject.transform);
                source.SetPositionAndRotation(new Vector3(0.1f * ++step, 1f + 0.1f * step, -2f), Quaternion.Euler(0f, 10f * step, 0f));
                Wire(_poses, part, source);
            }

            _network = new FakeNetwork();
        }

        [TearDown]
        public void DestroyThePlayerAndTable()
        {
            Object.DestroyImmediate(_playerObject);
            Object.DestroyImmediate(_matchObject);
            Object.DestroyImmediate(_tableObject);
        }

        [Test]
        public void TheHostSendsAndSeesPlayersExactlyWhereTheyStand()
        {
            var seen = new List<PlayerPose>();
            _poses.OpponentMoved += seen.Add;
            _network.IsHost = true;
            _poses.Attach(_network);

            _poses.SendNow();
            _network.ReceivePose(_network.SentPoses[0]);

            Assert.That(_network.SentPoses[0].Head.position, Is.EqualTo(PositionOf("_head")));
            Assert.That(_network.SentPoses[0].LeftHand.position, Is.EqualTo(PositionOf("_leftHand")));
            Assert.That(_network.SentPoses[0].RightHand.position, Is.EqualTo(PositionOf("_rightHand")));
            Assert.That(_network.SentPoses[0].Paddle.position, Is.EqualTo(PositionOf("_paddle")));
            Assert.That(seen[0].Paddle, Is.EqualTo(_network.SentPoses[0].Paddle));
        }

        [Test]
        public void TheJoiningPlayerSendsAndSeesPosesFromTheOtherEndOfTheTable()
        {
            var seen = new List<PlayerPose>();
            _poses.OpponentMoved += seen.Add;
            _poses.Attach(_network);
            var source = _playerObject.transform.Find("_paddle");
            var here = new Pose(source.position, source.rotation);
            var there = CourtMirror.Mirror(new PlayerPose(here, here, here, here), _match.Table.Frame).Paddle;

            _poses.SendNow();
            _network.ReceivePose(new PlayerPose(here, here, here, here));

            Assert.That(_network.SentPoses[0].Paddle, Is.EqualTo(there));
            Assert.That(seen[0].Paddle, Is.EqualTo(there));
        }

        Vector3 PositionOf(string part) => _playerObject.transform.Find(part).position;

        [Test]
        public void LeavingTheMatchRemovesTheOpponentAndStopsListening()
        {
            var moves = 0;
            var departures = 0;
            _poses.OpponentMoved += _ => moves++;
            _poses.OpponentLeft += () => departures++;
            _poses.Attach(_network);

            _poses.Detach();
            _network.ReceivePose(default);

            Assert.That(departures, Is.EqualTo(1));
            Assert.That(moves, Is.Zero);
        }

        static void Wire(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
