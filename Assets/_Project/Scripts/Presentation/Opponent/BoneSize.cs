using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class BoneSize : MonoBehaviour
    {
        [SerializeField] private Transform _bone;
        [SerializeField, Min(0.1f)] private float _scale = 1f;

        private void LateUpdate() => _bone.localScale = Vector3.one * _scale;
    }
}
