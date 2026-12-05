using System.Linq;
using NUnit.Framework;
using PingPong.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingPong.Tests
{
    public class GameLevelPrefabTests
    {
        private Scene _scene;
        private GameObject[] _roots;

        [OneTimeSetUp]
        public void OpenGameScene()
        {
            _scene = EditorSceneManager.OpenPreviewScene("Assets/_Project/Scenes/Game_GameFeel.unity");
            _roots = _scene.GetRootGameObjects();
        }

        [OneTimeTearDown]
        public void CloseGameScene() => EditorSceneManager.ClosePreviewScene(_scene);

        [Test]
        public void Editing_a_part_the_layout_does_not_have_is_refused()
        {
            Assert.Throws<System.ArgumentException>(() => LevelPrefabs.Edit(default, GameLevelLayout.Level, _ => { }, "Missing"));
        }

        [Test]
        public void The_game_scene_holds_nothing_but_its_level_prefab()
        {
            Assert.AreEqual(1, _roots.Length);
            Assert.AreEqual(GameLevelLayout.Level.PrefabPath, SourcePrefabOf(_roots[0]));
        }

        [Test]
        public void The_game_scene_keeps_no_changes_of_its_own_on_the_level_prefab()
        {
            Assert.IsEmpty(PrefabUtility.GetObjectOverrides(_roots[0]));
            Assert.IsEmpty(PrefabUtility.GetAddedGameObjects(_roots[0]));
            Assert.IsEmpty(PrefabUtility.GetAddedComponents(_roots[0]));
            Assert.IsEmpty(PrefabUtility.GetRemovedComponents(_roots[0]));
        }

        [Test]
        public void Every_part_of_the_level_layout_is_its_own_prefab() => AssertIsLayered(_roots[0].transform, GameLevelLayout.Level);

        [Test]
        public void Every_area_of_the_level_holds_only_parts_named_in_the_layout()
        {
            Assert.That(NamesUnder(_roots[0].transform), Is.EquivalentTo(GameLevelLayout.Level.Parts.Select(area => area.Name)));
            foreach (var area in GameLevelLayout.Level.Parts)
            {
                var found = _roots[0].transform.Find(area.Name);

                Assert.That(NamesUnder(found), Is.SubsetOf(area.Parts.Select(part => part.Name)), area.Name);
            }
        }

        private static void AssertIsLayered(Transform found, LevelPart part)
        {
            if (part.HasItsOwnPrefabAlready)
            {
                Assert.IsTrue(PrefabUtility.IsAnyPrefabInstanceRoot(found.gameObject), part.Name);
                return;
            }

            Assert.AreEqual(part.PrefabPath, SourcePrefabOf(found.gameObject), part.Name);
            foreach (var child in part.Parts)
            {
                var childFound = found.Find(child.Name);

                Assert.IsNotNull(childFound, child.Name);
                AssertIsLayered(childFound, child);
            }
        }

        private static string[] NamesUnder(Transform parent) => parent.Cast<Transform>().Select(child => child.name).ToArray();

        private static string SourcePrefabOf(GameObject part) => PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(part);
    }
}
