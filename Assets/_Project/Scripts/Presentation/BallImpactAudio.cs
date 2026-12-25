using PingPong.Core;
using PingPong.Gameplay;
using UnityEngine;

namespace PingPong.Presentation
{
    /// <summary>The ball's impact sounds: per-kind clips, speed-scaled volume and pitch variation.</summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class BallImpactAudio : MonoBehaviour
    {
        [SerializeField] PingPongBall _ball;
        [SerializeField] BallSoundSet _sounds;
        [SerializeField] ImpactStrengthProfile _strength;

        AudioSource _source;
        BallSoundSelector _selector;

        void Awake()
        {
            _source = GetComponent<AudioSource>();
            _source.playOnAwake = false;
            if (_sounds != null) _selector = new BallSoundSelector(_sounds, new SystemRandomSource());
        }

        void OnValidate()
        {
            Validation.Require(_ball, "the Ball", this);
            Validation.Require(_sounds, "a Ball Sound Set", this);
            Validation.Require(_strength, "an Impact Strength Profile", this);
        }

        void OnEnable() => _ball.Impact += Play;
        void OnDisable() => _ball.Impact -= Play;

        void Play(BallImpact impact)
        {
            if (_selector == null || _strength == null) return;
            if (!_selector.TrySelect(impact.Kind, impact.Speed, out BallSound sound)) return;
            _source.pitch = 1f + Random.Range(-sound.PitchVariation, sound.PitchVariation);
            _source.PlayOneShot(sound.Clip, _strength.Of(impact.Speed) * sound.Volume);
        }
    }
}
