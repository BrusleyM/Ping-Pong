using PingPong.Core;
using PingPong.Gameplay;
using UnityEngine;

namespace PingPong.Presentation
{
    /// <summary>Vibrates the controller holding a paddle on each hit, harder for faster returns.</summary>
    public sealed class PaddleHaptics : MonoBehaviour
    {
        [SerializeField] PaddleHitter _hitter;
        [Tooltip("The controller to vibrate.")]
        [SerializeField] Seam<IHaptics> _haptics;
        [Tooltip("Return speed that gives a full-strength pulse, m/s.")]
        [SerializeField, Min(0.1f)] float _fullStrengthSpeed = 12f;
        [Tooltip("Pulse length, seconds.")]
        [SerializeField, Min(0f)] float _pulseSeconds = 0.04f;
        [Tooltip("Strength of the pulse that says it is your serve.")]
        [SerializeField, Range(0f, 1f)] float _serveStrength = 0.5f;
        [Tooltip("Length of that pulse, seconds.")]
        [SerializeField, Min(0f)] float _serveSeconds = 0.15f;

        void OnValidate()
        {
            Validation.Require(_hitter, "the Paddle Hitter", this);
            Validation.Seam(_haptics, nameof(_haptics), this);
        }

        void OnEnable()
        {
            _hitter.Hit += OnHit;
            if (_hitter.Match != null) _hitter.Match.ServeOpened += OnServeOpened;
        }

        void OnDisable()
        {
            _hitter.Hit -= OnHit;
            if (_hitter != null && _hitter.Match != null) _hitter.Match.ServeOpened -= OnServeOpened;
        }

        void OnServeOpened(Side server)
        {
            if (server == _hitter.Player) _haptics.Value?.Pulse(_serveStrength, _serveSeconds);
        }

        void OnHit(PaddleHit hit) =>
            _haptics.Value?.Pulse(Mathf.Clamp01(hit.Velocity.magnitude / _fullStrengthSpeed), _pulseSeconds);
    }
}
