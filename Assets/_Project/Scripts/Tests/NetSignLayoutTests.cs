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
        private const string ProfilePath = "Assets/_Project/Settings/NetSigns/NetSignProfile.asset";
        private const string MatchPrefabPath = "Assets/_Project/Prefabs/Match.prefab";
        private const string TutorialPrefabPath = "Assets/_Project/Prefabs/Tutorial/Tutorial.prefab";
        private const float WidthToleranceMetres = 0.005f;

        private static NetSignProfile Profile => AssetDatabase.LoadAssetAtPath<NetSignProfile>(ProfilePath);

        private static float WidthInMetres(GameObject root, Transform sign)
        {
            var canvas = sign.Find("Canvas");
            var visual = canvas.Find("Visual");
            return ((RectTransform)visual).rect.width * canvas.lossyScale.x;
        }

        [Test]
        public void The_banner_is_one_point_eight_metres_wide_by_default()
        {
            Assert.AreEqual(1.8f, Profile.BannerWidthMetres, 1e-4f);
        }

        [Test]
        public void A_narrower_sign_keeps_its_bottom_edge_where_it_was_by_lowering_its_centre()
        {
            var profile = Profile;
            var wide = profile.CentreHeightMetres(2.4f, 0.2f);
            var narrow = profile.CentreHeightMetres(1.8f, 0.2f);

            Assert.AreEqual(2.4f * 0.2f * 0.5f - 1.8f * 0.2f * 0.5f, wide - narrow, 1e-4f);
        }

        [Test]
        public void The_banner_in_the_match_prefab_is_as_wide_as_the_profile_says()
        {
            var root = PrefabUtility.LoadPrefabContents(MatchPrefabPath);
            try
            {
                var banner = root.GetComponentInChildren<MatchBanner>(true).transform;

                Assert.AreEqual(Profile.BannerWidthMetres, WidthInMetres(root, banner), WidthToleranceMetres);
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

                Assert.AreEqual(Profile.PromptWidthMetres, WidthInMetres(root, prompt), WidthToleranceMetres);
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
            var announced = new System.Collections.Generic.List<bool>();
            modes.MenuOpenChanged += announced.Add;

            modes.SetMenuOpen(true);
            modes.SetMenuOpen(true);
            modes.SetMenuOpen(false);

            CollectionAssert.AreEqual(new[] { true, false }, announced);
            Object.DestroyImmediate(go);
        }
    }
}
