using UnityEngine;

namespace PingPong.EditorTools
{
    internal static class HudLayout
    {
        internal static readonly Vector2 PlateSize = new Vector2(566f, 340f);
        internal static readonly Vector2 BannerSize = new Vector2(1480f, 260f);
        internal static readonly Vector2 ServePillSize = new Vector2(170f, 52f);
        internal static readonly Vector2 NetSize = new Vector2(52f, 230f);
        internal const int DrawOverRoomGlassOrder = 100;
        internal const float BannerTitlePixels = 96f;
        internal const int IconSize = 144;
        internal const int SlicedSourceSize = 128;
        internal const float PlateRadius = 44f;
        internal const float PlateEdge = 8f;
        internal const float BannerRadius = 48f;
        internal const float BannerEdge = 10f;
    }
}
