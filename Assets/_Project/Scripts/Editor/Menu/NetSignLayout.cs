using PingPong.Presentation;
using PingPong.Tutorial;
using UnityEditor;
using UnityEngine;
using static PingPong.EditorTools.SetupHelpers;

namespace PingPong.EditorTools
{
    internal static class NetSignLayout
    {
        internal const string ProfilePath = "Assets/_Project/Settings/NetSigns/NetSignProfile.asset";

        [MenuItem("Ping Pong/Place Net Signs")]
        internal static void PlaceAll()
        {
            EditPrefab(HudBuilder.MatchPrefabPath, root => PlaceBanner(root.GetComponentInChildren<MatchBanner>(true).transform));
            EditPrefab(HudBuilder.TutorialPrefabPath, root => PlacePrompt(root.GetComponentInChildren<TutorialPromptView>(true).transform));
            Debug.Log("Ping Pong: Net signs placed.");
        }

        internal static NetSignProfile Profile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<NetSignProfile>(ProfilePath);
            if (profile != null)
            {
                return profile;
            }

            System.IO.Directory.CreateDirectory(System.IO.Path.GetDirectoryName(ProfilePath));
            profile = ScriptableObject.CreateInstance<NetSignProfile>();
            AssetDatabase.CreateAsset(profile, ProfilePath);
            return profile;
        }

        internal static float BannerWidthMetres => Profile().BannerWidthMetres;

        internal static float PromptWidthMetres => Profile().PromptWidthMetres;

        internal static void PlaceBanner(Transform banner)
        {
            var profile = Profile();
            Place(banner, profile.BannerWidthMetres, profile.BannerDepthMetres, profile);
        }

        internal static void PlacePrompt(Transform prompt)
        {
            var profile = Profile();
            Place(prompt, profile.PromptWidthMetres, profile.PromptDepthMetres, profile);
        }

        private static void Place(Transform sign, float widthMetres, float depth, NetSignProfile profile)
        {
            sign.Find("Canvas").localScale = Vector3.one * (widthMetres / HudLayout.BannerSize.x);
            sign.localPosition = new Vector3(0f, profile.CentreHeightMetres(widthMetres, HudLayout.BannerSize.y / HudLayout.BannerSize.x), depth);
        }
    }
}
