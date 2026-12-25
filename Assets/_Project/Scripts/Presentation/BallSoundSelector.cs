using System.Collections.Generic;
using PingPong.Core;
using PingPong.Gameplay;
using UnityEngine;

namespace PingPong.Presentation
{
    public readonly struct BallSound
    {
        public readonly AudioClip Clip;
        public readonly float Volume;
        public readonly float PitchVariation;

        public BallSound(AudioClip clip, float volume, float pitchVariation)
        {
            Clip = clip;
            Volume = volume;
            PitchVariation = pitchVariation;
        }
    }

    public sealed class BallSoundSelector
    {
        readonly BallSoundSet _sounds;
        readonly IRandomSource _random;
        readonly List<AudioClip> _takes = new List<AudioClip>();
        readonly Dictionary<object, AudioClip> _lastPlayed = new Dictionary<object, AudioClip>();

        public BallSoundSelector(BallSoundSet sounds, IRandomSource random)
        {
            _sounds = sounds;
            _random = random;
        }

        public bool TrySelect(ImpactKind kind, float speed, out BallSound sound)
        {
            sound = default;
            if (speed < _sounds.MinSpeed || !_sounds.TryFindTakes(kind, speed, _takes, out object source)) return false;
            _lastPlayed.TryGetValue(source, out AudioClip previous);
            AudioClip clip = _takes[TakePicker.Next(_takes.Count, _takes.IndexOf(previous), _random)];
            _lastPlayed[source] = clip;
            ContactSounds tuning = _sounds.For(kind);
            sound = new BallSound(clip, tuning.Volume, tuning.PitchVariation);
            return true;
        }
    }
}
