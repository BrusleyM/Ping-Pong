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
        public void TheReplicatorOfTheMatchPrefabPlaysThatMatch()
        {
            var match = AssetDatabase.LoadAssetAtPath<GameObject>(MatchPrefab);

            var replicator = match.GetComponent<MatchReplicator>();

            var wired = new SerializedObject(replicator).FindProperty("_match").objectReferenceValue;
            Assert.That(wired, Is.SameAs(match.GetComponent<MatchController>()));
        }

        [Test]
        public void TheGameModeControllerOfTheMatchPrefabUsesThatReplicator()
        {
            var match = AssetDatabase.LoadAssetAtPath<GameObject>(MatchPrefab);

            var wired = new SerializedObject(match.GetComponent<GameModeController>()).FindProperty("_replicator").objectReferenceValue;

            Assert.That(wired, Is.SameAs(match.GetComponent<MatchReplicator>()));
        }

        [Test]
        public void ReplacingTheServicesForgetsAPendingOnlineMatch()
        {
            AppServices.PendingOnline = PingPong.Core.OnlineRole.Client;

            AppServices.Replace(null, null);

            Assert.That(AppServices.PendingOnline, Is.Null);
        }
    }
}
