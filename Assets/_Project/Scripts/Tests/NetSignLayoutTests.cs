using NUnit.Framework;
using PingPong.EditorTools;
using PingPong.Presentation;
using PingPong.Tutorial;
using UnityEditor;
using UnityEngine;

namespace PingPong.Tests
{
    public class NetSignLayoutTests
    {
        private const string MatchPrefabPath = "Assets/_Project/Prefabs/Match.prefab";
        private const string TutorialPrefabPath = "Assets/_Project/Prefabs/Tutorial/Tutorial.prefab";
        private const float WidthToleranceMetres = 0.005f;

        private static NetSignProfile Profile => AssetDatabase.LoadAssetAtPath<NetSignProfile>(NetSignProfile.AssetPath);

        private static float WidthInMetres(Transform sign)
        {
            var canvas = sign.Find("Canvas");
            var visual = canvas.Find("Visual");
            return ((RectTransform)visual).rect.width * canvas.lossyScale.x;
        }

        [Test]
        public void The_banner_text_floors_are_the_readable_sizes_agreed_for_the_table()
        {
            Assert.AreEqual(0.108f, Profile.BannerTitleHeightMetres, 1e-4f);
            Assert.AreEqual(0.063f, Profile.BannerReasonHeightMetres, 1e-4f);
        }

        private static float BottomEdgeAboveFloor(Transform sign)
        {
            var canvas = sign.Find("Canvas");
            var visual = (RectTransform)canvas.Find("Visual");
            return sign.position.y - visual.rect.height * canvas.lossyScale.y * 0.5f;
        }

        [Test]
        public void The_banner_bottom_edge_in_the_match_prefab_sits_where_the_profile_says()
        {
            var root = PrefabUtility.LoadPrefabContents(MatchPrefabPath);
            try
            {
                var banner = root.GetComponentInChildren<MatchBanner>(true).transform;

                Assert.AreEqual(Profile.BottomEdgeAboveFloorMetres, BottomEdgeAboveFloor(banner), WidthToleranceMetres);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void The_prompt_bottom_edge_in_the_tutorial_prefab_sits_where_the_profile_says()
        {
            var root = PrefabUtility.LoadPrefabContents(TutorialPrefabPath);
            try
            {
                var prompt = root.GetComponentInChildren<TutorialPromptView>(true).transform;

                Assert.AreEqual(Profile.BottomEdgeAboveFloorMetres, BottomEdgeAboveFloor(prompt), WidthToleranceMetres);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void The_banner_in_the_match_prefab_is_between_one_and_a_half_and_one_point_eight_metres_wide_and_about_a_third_of_a_metre_tall()
        {
            var root = PrefabUtility.LoadPrefabContents(MatchPrefabPath);
            try
            {
                var banner = root.GetComponentInChildren<MatchBanner>(true).transform;
                var visual = (RectTransform)banner.Find("Canvas").Find("Visual");
                var scale = banner.Find("Canvas").lossyScale.x;

                Assert.That(WidthInMetres(banner), Is.InRange(1.5f, 1.8f));
                Assert.That(visual.rect.height * scale, Is.InRange(0.25f, 0.35f));
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void The_banner_title_and_reason_are_drawn_at_least_as_tall_as_the_profile_floors()
        {
            var root = PrefabUtility.LoadPrefabContents(MatchPrefabPath);
            try
            {
                var banner = root.GetComponentInChildren<MatchBanner>(true);
                var scale = banner.transform.Find("Canvas").lossyScale.x;
                var serialized = new SerializedObject(banner);

                Assert.GreaterOrEqual(serialized.FindProperty("_titleSize").floatValue * scale, Profile.BannerTitleHeightMetres - WidthToleranceMetres);
                Assert.GreaterOrEqual(serialized.FindProperty("_reasonSize").floatValue * scale, Profile.BannerReasonHeightMetres - WidthToleranceMetres);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void The_prompt_in_the_tutorial_prefab_is_as_wide_as_the_profile_says()
        {
            var root = PrefabUtility.LoadPrefabContents(TutorialPrefabPath);
            try
            {
                var prompt = root.GetComponentInChildren<TutorialPromptView>(true).transform;

                Assert.AreEqual(Profile.PromptWidthMetres, WidthInMetres(prompt), WidthToleranceMetres);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        [Test]
        public void Opening_the_menu_is_announced_once_and_closing_it_once()
        {
            var go = new GameObject("modes");
            go.SetActive(false);
            var modes = go.AddComponent<PingPong.Gameplay.GameModeController>();
            try
            {
                var announced = new System.Collections.Generic.List<bool>();
                modes.MenuOpenChanged += announced.Add;

                modes.SetMenuOpen(true);
                modes.SetMenuOpen(true);
                modes.SetMenuOpen(false);

                CollectionAssert.AreEqual(new[] { true, false }, announced);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
