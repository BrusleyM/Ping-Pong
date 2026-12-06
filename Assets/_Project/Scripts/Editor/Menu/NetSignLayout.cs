using PingPong.Presentation;
using PingPong.Tutorial;
using UnityEditor;
using UnityEngine;
using static PingPong.EditorTools.SetupHelpers;

namespace PingPong.EditorTools
{
    internal static class NetSignLayout
    {
        [MenuItem("Ping Pong/Place Net Signs")]
        internal static void PlaceAll()
        {
            EditPrefab(HudBuilder.MatchPrefabPath, root => PlaceBanner(root.GetComponentInChildren<MatchBanner>(true)));
            EditPrefab(HudBuilder.TutorialPrefabPath, root => PlacePrompt(root.GetComponentInChildren<TutorialPromptView>(true).transform));
            Debug.Log("Ping Pong: Net signs placed.");
        }

        internal static NetSignProfile Profile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<NetSignProfile>(NetSignProfile.AssetPath);
            if (profile == null)
            {
                throw new System.InvalidOperationException($"The net sign profile is missing at {NetSignProfile.AssetPath}.");
            }

            return profile;
        }

        internal static float CanvasScale(float widthMetres) => widthMetres / HudLayout.BannerSize.x;

        internal static float BannerCanvasScale => Profile().BannerTitleHeightMetres / HudLayout.BannerTitlePixels;

        internal static float BannerWidthMetres => HudLayout.BannerSize.x * BannerCanvasScale;

        internal static float BannerReasonPixels => Mathf.Round(Profile().BannerReasonHeightMetres / BannerCanvasScale);

        internal static float PromptWidthMetres => Profile().PromptWidthMetres;

        internal static void PlaceBanner(MatchBanner banner)
        {
            var profile = Profile();
            Place(banner.transform, BannerWidthMetres, profile.BannerDepthMetres, profile);
            SetF(banner, "_titleSize", HudLayout.BannerTitlePixels);
            SetF(banner, "_reasonSize", BannerReasonPixels);
        }

        internal static void PlacePrompt(Transform prompt)
        {
            var profile = Profile();
            Place(prompt, profile.PromptWidthMetres, profile.PromptDepthMetres, profile);
        }

        private static void Place(Transform sign, float widthMetres, float depth, NetSignProfile profile)
        {
            var canvas = sign.Find("Canvas");
            if (canvas == null)
            {
                throw new System.InvalidOperationException($"{sign.name} has no Canvas child to scale.");
            }

            canvas.localScale = Vector3.one * CanvasScale(widthMetres);
            sign.localPosition = new Vector3(0f, profile.CentreHeightMetres(widthMetres, HudLayout.BannerSize.y / HudLayout.BannerSize.x), depth);
        }
    }
}
