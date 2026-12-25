using System.Collections.Generic;
using PingPong.Core;
using PingPong.Gameplay;
using UnityEngine;

namespace PingPong.Presentation
{
    [CreateAssetMenu(menuName = "Ping Pong/Ball Sound Set")]
    public sealed class BallSoundSet : ScriptableObject
    {
        [SerializeField] ContactSounds _table = new ContactSounds();
        [SerializeField] ContactSounds _paddle = new ContactSounds();
        [SerializeField] ContactSounds _net = new ContactSounds();
        [SerializeField] ContactSounds _other = new ContactSounds();
        [SerializeField] ContactSounds _edge = new ContactSounds();
        [Tooltip("Played when neither the contact nor its stand-ins have any take.")]
        [SerializeField] AudioClip _fallback;
        [Tooltip("Impacts slower than this are silent (rolling, resting).")]
        [SerializeField, Min(0f)] float _minSpeed = 0.3f;

        public float MinSpeed => _minSpeed;

        public ContactSounds For(ImpactKind kind) => kind switch
        {
            ImpactKind.Table => _table,
            ImpactKind.Paddle => _paddle,
            ImpactKind.Net => _net,
            ImpactKind.Edge => _edge,
            _ => _other,
        };

        public bool TryFindTakes(ImpactKind kind, float speed, List<AudioClip> takes, out object source)
        {
            ImpactLayer layer = For(kind).LayerFor(speed);
            if (TryFindIn(For(kind), layer, takes, out source)) return true;
            if (kind == ImpactKind.Edge && TryFindIn(_other, layer, takes, out source)) return true;
            if (TryFindIn(_table, layer, takes, out source)) return true;
            takes.Clear();
            if (_fallback == null) return false;
            takes.Add(_fallback);
            source = _fallback;
            return true;
        }

        static bool TryFindIn(ContactSounds sounds, ImpactLayer layer, List<AudioClip> takes, out object source)
        {
            bool found = sounds.TryFindTakes(layer, takes, out AudioClip[] layerTakes);
            source = layerTakes;
            return found;
        }
    }
}
