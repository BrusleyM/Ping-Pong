using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class TableDimensionsTests
    {
        private const string PrefabPath = "Assets/_Project/Prefabs/General/Table_Tennis.prefab";
        private const float Tolerance = 0.002f;
        private const float EdgeLineTolerance = 0.006f;

        private GameObject _instance;
        private PingPongTable _table;

        [SetUp]
        public void PlaceTheTableOnTheFloor()
        {
            _instance = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath), Vector3.zero, Quaternion.identity);
            _table = _instance.GetComponentInChildren<PingPongTable>();
            _table.Rebuild();
            Physics.SyncTransforms();
        }

        [TearDown]
        public void RemoveTheTable() => Object.DestroyImmediate(_instance);

        [Test]
        public void TheBallPlaysOnARegulationSurfaceAndNet()
        {
            TableFrame frame = _table.Frame;
            Assert.That(frame.HalfLength * 2f, Is.EqualTo(TableFrame.StandardLength).Within(Tolerance), "length");
            Assert.That(frame.HalfWidth * 2f, Is.EqualTo(TableFrame.StandardWidth).Within(Tolerance), "width");
            Assert.That(frame.SurfaceCenter.y, Is.EqualTo(TableFrame.StandardHeight).Within(Tolerance), "height");
            Bounds net = _table.Net.bounds;
            Assert.That(net.min.y, Is.EqualTo(TableFrame.StandardHeight).Within(Tolerance), "net foot");
            Assert.That(net.size.y, Is.EqualTo(TableFrame.StandardNetHeight).Within(Tolerance), "net height");
            Assert.That(Mathf.Max(net.size.x, net.size.z), Is.EqualTo(TableFrame.StandardNetSpan).Within(Tolerance), "net span");
        }

        [Test]
        public void TheVisibleSurfaceMatchesTheOneTheBallHits()
        {
            Vector3[] surface = UpwardFacingVertices(_table.Top.GetComponent<MeshFilter>())
                .Where(v => Mathf.Abs(v.y - TableFrame.StandardHeight) < Tolerance).ToArray();
            Assert.That(surface, Is.Not.Empty, "no visible surface at playing height");
            Bounds top = _table.Top.bounds;
            Assert.That(surface.Max(v => v.x) - surface.Min(v => v.x), Is.EqualTo(top.size.x).Within(EdgeLineTolerance), "along x");
            Assert.That(surface.Max(v => v.z) - surface.Min(v => v.z), Is.EqualTo(top.size.z).Within(EdgeLineTolerance), "along z");
        }

        [Test]
        public void TheFloorIsOneRegulationHeightBelowTheSurface() =>
            Assert.That(_table.Frame.FloorHeight, Is.EqualTo(0f).Within(Tolerance));

        [Test]
        public void TheVisibleNetPostsReachTheRegulationHeightAndSpan()
        {
            Bounds all = _instance.GetComponentsInChildren<Renderer>().Select(r => r.bounds)
                .Aggregate((a, b) => { a.Encapsulate(b); return a; });
            Assert.That(all.max.y, Is.EqualTo(TableFrame.StandardHeight + TableFrame.StandardNetHeight).Within(Tolerance), "net top");
            Assert.That(Mathf.Min(all.size.x, all.size.z), Is.EqualTo(TableFrame.StandardNetSpan).Within(Tolerance), "post to post");
        }

        private static IEnumerable<Vector3> UpwardFacingVertices(MeshFilter filter)
        {
            Vector3[] world = filter.sharedMesh.vertices.Select(filter.transform.TransformPoint).ToArray();
            int[] triangles = filter.sharedMesh.triangles;
            for (int i = 0; i < triangles.Length; i += 3)
            {
                Vector3 a = world[triangles[i]], b = world[triangles[i + 1]], c = world[triangles[i + 2]];
                if (Vector3.Cross(b - a, c - a).normalized.y > 0.99f)
                {
                    yield return a;
                    yield return b;
                    yield return c;
                }
            }
        }
    }
}
