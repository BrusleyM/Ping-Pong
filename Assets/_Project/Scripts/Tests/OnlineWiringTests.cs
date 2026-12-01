using NUnit.Framework;
using PingPong.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PingPong.Tests
{
    public class OnlineWiringTests
    {
        const string MatchPrefab = "Assets/_Project/Prefabs/Match.prefab";

        [Test]
        public void TheMatchPrefabOffersOnlinePlay()
        {
            var match = AssetDatabase.LoadAssetAtPath<GameObject>(MatchPrefab);

            Assert.That(match.GetComponent<GameModeController>().OnlineAvailable, Is.True);
        }

        [Test]
        public void TheReplicatorPlaysTheMatchOfThePrefab()
        {
            var match = AssetDatabase.LoadAssetAtPath<GameObject>(MatchPrefab);

            var replicator = match.GetComponent<MatchReplicator>();

            var wired = new SerializedObject(replicator).FindProperty("_match").objectReferenceValue;
            Assert.That(wired, Is.SameAs(match.GetComponent<MatchController>()));
        }
    }
}
