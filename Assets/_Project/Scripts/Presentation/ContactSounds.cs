using System;
using System.Collections.Generic;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Presentation
{
    [Serializable]
    public sealed class ContactSounds
    {
        [SerializeField] AudioClip[] _soft = Array.Empty<AudioClip>();
        [SerializeField] AudioClip[] _medium = Array.Empty<AudioClip>();
        [SerializeField] AudioClip[] _hard = Array.Empty<AudioClip>();
        [SerializeField, Min(0f)] float _mediumFromSpeed = 2.5f;
        [SerializeField, Min(0f)] float _hardFromSpeed = 5f;
        [SerializeField, Range(0f, 1f)] float _volume = 1f;
        [SerializeField, Range(0f, 0.2f)] float _pitchVariation = 0.05f;

        public float Volume => _volume;
        public float PitchVariation => _pitchVariation;

        public ImpactLayer LayerFor(float speed) => ImpactLayers.For(speed, _mediumFromSpeed, _hardFromSpeed);

        public bool TryFindTakes(ImpactLayer wanted, List<AudioClip> takes, out AudioClip[] source)
        {
            foreach (ImpactLayer layer in NearestFirst(wanted))
            {
                source = TakesOf(layer);
                takes.Clear();
                if (source == null) continue;
                foreach (AudioClip clip in source)
                    if (clip != null && !takes.Contains(clip)) takes.Add(clip);
                if (takes.Count > 0) return true;
            }
            source = null;
            return false;
        }

        AudioClip[] TakesOf(ImpactLayer layer) => layer switch
        {
            ImpactLayer.Soft => _soft,
            ImpactLayer.Medium => _medium,
            _ => _hard,
        };

        static ImpactLayer[] NearestFirst(ImpactLayer wanted) => wanted switch
        {
            ImpactLayer.Soft => SoftFirst,
            ImpactLayer.Medium => MediumFirst,
            _ => HardFirst,
        };

        static readonly ImpactLayer[] SoftFirst = { ImpactLayer.Soft, ImpactLayer.Medium, ImpactLayer.Hard };
        static readonly ImpactLayer[] MediumFirst = { ImpactLayer.Medium, ImpactLayer.Soft, ImpactLayer.Hard };
        static readonly ImpactLayer[] HardFirst = { ImpactLayer.Hard, ImpactLayer.Medium, ImpactLayer.Soft };
    }
}
