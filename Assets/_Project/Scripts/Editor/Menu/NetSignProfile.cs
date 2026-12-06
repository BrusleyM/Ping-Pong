using UnityEngine;

namespace PingPong.EditorTools
{
    public sealed class NetSignProfile : ScriptableObject
    {
        public const string AssetPath = "Assets/_Project/Settings/NetSigns/NetSignProfile.asset";

        [SerializeField, Min(0.5f)] private float _bannerWidthMetres = 1.8f;
        [SerializeField, Min(0.5f)] private float _promptWidthMetres = 2.4f;
        [SerializeField, Min(0f)] private float _bottomEdgeAboveFloorMetres = 1.04f;
        [SerializeField] private float _bannerDepthMetres = 1.6f;
        [SerializeField] private float _promptDepthMetres = 1.72f;

        public float BannerWidthMetres => _bannerWidthMetres;
        public float PromptWidthMetres => _promptWidthMetres;
        public float BannerDepthMetres => _bannerDepthMetres;
        public float PromptDepthMetres => _promptDepthMetres;

        public float BottomEdgeAboveFloorMetres => _bottomEdgeAboveFloorMetres;

        public float CentreHeightMetres(float widthMetres, float signAspectHeightOverWidth) =>
            _bottomEdgeAboveFloorMetres + widthMetres * signAspectHeightOverWidth * 0.5f;
    }
}
