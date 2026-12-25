using PingPong.Core;
using UnityEngine;

namespace PingPong.Presentation
{
    [CreateAssetMenu(menuName = "Ping Pong/Impact Strength Profile")]
    public sealed class ImpactStrengthProfile : ScriptableObject
    {
        [Tooltip("Impact speed (m/s) that gives full volume and a full-strength pulse.")]
        [SerializeField, Min(0.1f)] float _fullStrengthSpeed = 8f;

        public float Of(float speed) => ImpactIntensity.Of(speed, _fullStrengthSpeed);
    }
}
