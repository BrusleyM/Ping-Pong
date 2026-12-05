using System.Linq;
using NUnit.Framework;
using PingPong.GameFeel.EditorTools;
using UnityEditor;
using UnityEngine;

namespace PingPong.GameFeel.Tests
{
    public class StadiumPrefabLayerTests
    {
        GameObject _stadium;

        [OneTimeSetUp]
        public void LoadStadium() => _stadium = PrefabUtility.LoadPrefabContents(StadiumPrefabs.StadiumPath);

        [OneTimeTearDown]
        public void UnloadStadium() => PrefabUtility.UnloadPrefabContents(_stadium);

        [TestCase("Assets/_Project/Scenes/Game_GameFeel.unity")]
        [TestCase("Assets/_Project/Scenes/Game_Online.unity")]
        public void The_game_scene_uses_the_shared_stadium_prefab(string scenePath)
        {
            CollectionAssert.Contains(AssetDatabase.GetDependencies(scenePath, false), StadiumPrefabs.StadiumPath);
        }

        [Test]
        public void Every_stadium_section_is_its_own_prefab()
        {
            var sections = _stadium.transform.Find(StadiumPrefabs.GeneratedName).Cast<Transform>().ToList();

            Assert.IsNotEmpty(sections);
            foreach (var section in sections)
                Assert.AreEqual($"{StadiumPrefabs.SectionFolder}/{section.name}.prefab", SourcePrefabOf(section));
        }

        [Test]
        public void Every_repeated_stadium_item_shares_one_prefab()
        {
            var transforms = _stadium.GetComponentsInChildren<Transform>(true);
            foreach (var itemName in StadiumPrefabs.RepeatedItemNames)
            {
                var items = transforms.Where(t => t.name == itemName).ToList();

                Assert.IsNotEmpty(items, itemName);
                foreach (var item in items)
                    Assert.AreEqual($"{StadiumPrefabs.ItemFolder}/{itemName}.prefab", SourcePrefabOf(item));
            }
        }

        static string SourcePrefabOf(Transform part) =>
            PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(part.gameObject);
    }
}
