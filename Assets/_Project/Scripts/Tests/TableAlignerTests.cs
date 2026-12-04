using System.Collections.Generic;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class TableAlignerTests
    {
        const string MatchPrefab = "Assets/_Project/Prefabs/Match.prefab";

        readonly List<GameObject> _created = new List<GameObject>();
        TableAligner _aligner;
        MatchController _match;
        Transform _rig;

        [SetUp]
        public void BuildAPlayerBesideATable()
        {
            var tableObject = Create("Table");
            tableObject.AddComponent<BoxCollider>().size = new Vector3(TableFrame.StandardWidth, 0.02f, TableFrame.StandardLength);
            var table = tableObject.AddComponent<PingPongTable>();
            Wire(table, "_top", tableObject.GetComponent<BoxCollider>());
            var matchObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MatchPrefab));
            _created.Add(matchObject);
            _match = matchObject.GetComponent<MatchController>();
            Wire(_match.Ball, "_table", table);
            _rig = Create("Rig").transform;
            _rig.position = new Vector3(0f, 0f, -2f);
            _aligner = Create("Aligner").AddComponent<TableAligner>();
            Wire(_aligner, "_match", _match);
            Wire(_aligner, "_modes", matchObject.GetComponent<GameModeController>());
            Wire(_aligner, "_rig", _rig);
        }

        [TearDown]
        public void DestroyEverything()
        {
            foreach (var created in _created) Object.DestroyImmediate(created);
            _created.Clear();
        }

        [Test]
        public void MarkingBothEndsTurnsAndMovesThePlayerOntoTheTable()
        {
            var table = _match.Table.Frame;
            var turn = Quaternion.Euler(0f, 40f, 0f);
            var shift = new Vector3(0.6f, 0f, 0.4f);
            var before = _rig.position;
            _aligner.Begin();

            _aligner.Mark(turn * table.PointOnSide(Side.Near, 0f, table.HalfLength) + shift);
            _aligner.Mark(turn * table.PointOnSide(Side.Far, 0f, table.HalfLength) + shift);

            Assert.That(_aligner.Step, Is.EqualTo(TableAlignmentStep.Aligned));
            Assert.That(Vector3.Distance(_rig.position, Quaternion.Inverse(turn) * (before - shift)), Is.LessThan(0.001f));
            Assert.That(Quaternion.Angle(_rig.rotation, Quaternion.Inverse(turn)), Is.LessThan(0.01f));
        }

        [Test]
        public void MarksTooCloseTogetherAskForBothEndsAgain()
        {
            var before = _rig.position;
            _aligner.Begin();

            _aligner.Mark(Vector3.zero);
            _aligner.Mark(Vector3.forward);
            _aligner.Mark(Vector3.zero);

            Assert.That(_aligner.Step, Is.EqualTo(TableAlignmentStep.MarkOtherEnd));
            Assert.That(_rig.position, Is.EqualTo(before));
        }

        [Test]
        public void MarksMadeWithoutAskingToAlignAreIgnored()
        {
            _aligner.Mark(Vector3.zero);

            Assert.That(_aligner.Step, Is.EqualTo(TableAlignmentStep.Idle));
        }

        GameObject Create(string name)
        {
            var created = new GameObject(name);
            _created.Add(created);
            return created;
        }

        static void Wire(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
