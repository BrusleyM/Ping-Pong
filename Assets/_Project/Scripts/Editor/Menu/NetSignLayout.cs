using PingPong.Presentation;
using PingPong.Tutorial;
using UnityEditor;
using UnityEngine;
using static PingPong.EditorTools.SetupHelpers;

namespace PingPong.EditorTools
{
    internal static class NetSignLayout
    {
        internal const float HeightAboveFloor = 1.25f;
        internal const float BannerDepth = 1.6f;
        internal const float PromptDepth = 1.72f;

        [MenuItem("Ping Pong/Place Net Signs")]
        internal static void PlaceAll()
        {
            EditPrefab(HudBuilder.MatchPrefabPath, root => PlaceBanner(root.GetComponentInChildren<MatchBanner>(true).transform));
            EditPrefab(HudBuilder.TutorialPrefabPath, root => PlacePrompt(root.GetComponentInChildren<TutorialPromptView>(true).transform));
            Debug.Log("Ping Pong: Net signs placed.");
        }

        internal static void PlaceBanner(Transform banner) => Place(banner, BannerDepth);

        internal static void PlacePrompt(Transform prompt) => Place(prompt, PromptDepth);

        private static void Place(Transform sign, float depth)
        {
            sign.localPosition = new Vector3(0f, HeightAboveFloor, depth);
        }
    }
}
