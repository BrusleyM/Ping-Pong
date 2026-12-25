using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PingPong.EditorTools;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PingPong.Tests
{
    public class LevelPrefabTests
    {
        private static readonly Dictionary<string, LevelPart[]> RootsByScene = new Dictionary<string, LevelPart[]>
        {
            { "Assets/_Project/Scenes/Game_GameFeel.unity", new[] { GameLevelLayout.Level } },
            { "Assets/_Project/Scenes/Menu.unity", new[] { MenuLevelLayout.Level, MenuLevelLayout.Network } },
        };

        private static IEnumerable<string> Scenes => RootsByScene.Keys;

        private static void InScene(string path, System.Action<GameObject[], LevelPart[]> assert)
        {
            var scene = EditorSceneManager.OpenPreviewScene(path);
            try
            {
                assert(scene.GetRootGameObjects(), RootsByScene[path]);
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        [Test]
        public void Every_scene_in_the_build_has_a_level_layout()
        {
            Assert.That(EditorBuildSettings.scenes.Select(scene => scene.path), Is.SubsetOf(Scenes));
        }

        [Test]
        public void Editing_a_part_the_layout_does_not_have_is_refused()
        {
            Assert.Throws<System.ArgumentException>(() => LevelPrefabs.Edit(default(Scene), GameLevelLayout.Level, _ => { }, "Missing"));
        }

        [TestCaseSource(nameof(Scenes))]
        public void The_scene_holds_nothing_but_its_layout_roots(string path) => InScene(path, (roots, layout) =>
        {
            Assert.That(roots.Select(root => root.name), Is.EquivalentTo(layout.Select(part => part.Name)));
            foreach (var part in layout)
            {
                AssertIsLayered(roots.Single(root => root.name == part.Name).transform, part);
            }
        });

        [TestCaseSource(nameof(Scenes))]
        public void The_scene_keeps_no_changes_of_its_own_on_its_level_prefabs(string path) => InScene(path, (roots, _) =>
        {
            foreach (var root in roots)
            {
                Assert.IsEmpty(PrefabUtility.GetObjectOverrides(root), root.name);
                Assert.IsEmpty(PrefabUtility.GetAddedGameObjects(root), root.name);
                Assert.IsEmpty(PrefabUtility.GetAddedComponents(root), root.name);
                Assert.IsEmpty(PrefabUtility.GetRemovedComponents(root), root.name);
            }
        });

        [TestCaseSource(nameof(Scenes))]
        public void Every_area_of_the_level_holds_only_parts_named_in_the_layout(string path) => InScene(path, (roots, layout) =>
        {
            var level = layout[0];
            var found = roots.Single(root => root.name == level.Name).transform;

            Assert.That(NamesUnder(found), Is.EquivalentTo(level.Parts.Select(area => area.Name)));
            foreach (var area in level.Parts)
            {
                Assert.That(NamesUnder(found.Find(area.Name)), Is.SubsetOf(area.Parts.Select(part => part.Name)), area.Name);
            }
        });

        private static void AssertIsLayered(Transform found, LevelPart part)
        {
            if (part.HasItsOwnPrefabAlready)
            {
                Assert.IsTrue(PrefabUtility.IsAnyPrefabInstanceRoot(found.gameObject), part.Name);
                if (part.SharedPath != null)
                {
                    Assert.AreEqual(part.SharedPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(found.gameObject), part.Name);
                }

                return;
            }

            Assert.AreEqual(part.PrefabPath, PrefabUtility.GetPrefabAssetPathOfNearestInstanceRoot(found.gameObject), part.Name);
            foreach (var child in part.Parts)
            {
                var childFound = found.Find(child.Name);

                Assert.IsNotNull(childFound, child.Name);
                AssertIsLayered(childFound, child);
            }
        }

        private static string[] NamesUnder(Transform parent) => parent.Cast<Transform>().Select(child => child.name).ToArray();
    }
}
