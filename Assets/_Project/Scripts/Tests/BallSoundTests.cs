using System;
using System.Collections.Generic;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Gameplay;
using PingPong.Presentation;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace PingPong.Tests
{
    public sealed class BallSoundTests
    {
        const float Soft = 1f, Medium = 3f, Hard = 7f;

        readonly List<Object> _created = new List<Object>();
        BallSoundSet _sounds;
        BallSoundSelector _selector;

        [SetUp]
        public void SetUp()
        {
            _sounds = ScriptableObject.CreateInstance<BallSoundSet>();
            _created.Add(_sounds);
            _selector = new BallSoundSelector(_sounds, new SystemRandomSource());
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created) Object.DestroyImmediate(created);
            _created.Clear();
        }

        [Test]
        public void Each_speed_plays_a_take_from_its_own_layer()
        {
            AudioClip soft = Assign("_table._soft"), medium = Assign("_table._medium"), hard = Assign("_table._hard");

            Assert.That(Played(ImpactKind.Table, Soft), Is.SameAs(soft));
            Assert.That(Played(ImpactKind.Table, Medium), Is.SameAs(medium));
            Assert.That(Played(ImpactKind.Table, Hard), Is.SameAs(hard));
        }

        [Test]
        public void An_empty_layer_borrows_the_nearest_one_of_the_same_contact()
        {
            AudioClip soft = Assign("_net._soft");
            Assign("_table._hard");

            Assert.That(Played(ImpactKind.Net, Hard), Is.SameAs(soft));
        }

        [Test]
        public void An_edge_without_takes_sounds_like_other_surfaces()
        {
            AudioClip other = Assign("_other._medium");
            Assign("_table._medium");

            Assert.That(Played(ImpactKind.Edge, Medium), Is.SameAs(other));
        }

        [Test]
        public void A_contact_without_takes_sounds_like_the_table()
        {
            AudioClip table = Assign("_table._soft");

            Assert.That(Played(ImpactKind.Paddle, Medium), Is.SameAs(table));
        }

        [Test]
        public void A_set_without_takes_plays_the_fallback_clip()
        {
            AudioClip fallback = Clip();
            var serialized = new SerializedObject(_sounds);
            serialized.FindProperty("_fallback").objectReferenceValue = fallback;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            Assert.That(Played(ImpactKind.Edge, Hard), Is.SameAs(fallback));
        }

        [Test]
        public void The_same_take_never_plays_twice_in_a_row()
        {
            Assign("_paddle._soft", 3);
            AudioClip previous = Played(ImpactKind.Paddle, Soft);
            for (int hit = 0; hit < 50; hit++)
            {
                AudioClip next = Played(ImpactKind.Paddle, Soft);
                Assert.That(next, Is.Not.SameAs(previous));
                previous = next;
            }
        }

        [Test]
        public void A_clip_listed_twice_still_never_plays_twice_in_a_row()
        {
            var serialized = new SerializedObject(_sounds);
            SerializedProperty takes = serialized.FindProperty("_paddle._soft");
            takes.arraySize = 3;
            AudioClip repeated = Clip(), other = Clip();
            takes.GetArrayElementAtIndex(0).objectReferenceValue = repeated;
            takes.GetArrayElementAtIndex(1).objectReferenceValue = repeated;
            takes.GetArrayElementAtIndex(2).objectReferenceValue = other;
            serialized.ApplyModifiedPropertiesWithoutUndo();

            AudioClip previous = Played(ImpactKind.Paddle, Soft);
            for (int hit = 0; hit < 20; hit++)
            {
                AudioClip next = Played(ImpactKind.Paddle, Soft);
                Assert.That(next, Is.Not.SameAs(previous));
                previous = next;
            }
        }

        [Test]
        public void A_resting_ball_makes_no_sound()
        {
            Assign("_table._soft");

            Assert.That(_selector.TrySelect(ImpactKind.Table, 0.1f, out _), Is.False);
        }

        [Test]
        public void The_ball_prefab_has_a_sound_for_every_contact_at_every_strength()
        {
            var audio = new SerializedObject(Component<BallImpactAudio>("Ball"));
            var sounds = (BallSoundSet)audio.FindProperty("_sounds").objectReferenceValue;
            Assert.That(sounds, Is.Not.Null);
            var selector = new BallSoundSelector(sounds, new SystemRandomSource());

            foreach (ImpactKind kind in Enum.GetValues(typeof(ImpactKind)))
            {
                ContactSounds contact = sounds.For(kind);
                Assert.That(contact.LayerFor(Medium), Is.EqualTo(ImpactLayer.Medium), $"{kind} thresholds");
                Assert.That(contact.LayerFor(Hard), Is.EqualTo(ImpactLayer.Hard), $"{kind} thresholds");
            }

            foreach (ImpactKind kind in Enum.GetValues(typeof(ImpactKind)))
            foreach (float speed in new[] { Soft, Medium, Hard })
                Assert.That(selector.TrySelect(kind, speed, out _), Is.True, $"{kind} at {speed}");
        }

        [Test]
        public void Only_paddle_and_table_hits_use_the_new_clips_on_the_ball_prefab()
        {
            var audio = new SerializedObject(Component<BallImpactAudio>("Ball"));
            var sounds = (BallSoundSet)audio.FindProperty("_sounds").objectReferenceValue;
            var selector = new BallSoundSelector(sounds, new SystemRandomSource());
            var tableTakes = new List<AudioClip>();
            Assert.That(sounds.For(ImpactKind.Table).TryFindTakes(ImpactLayer.Medium, tableTakes, out _), Is.True);
            Assert.That(tableTakes, Has.Count.EqualTo(4));

            foreach (float speed in new[] { Soft, Medium, Hard })
            {
                Assert.That(Name(ImpactKind.Paddle), Is.EqualTo("PaddleHit"));
                Assert.That(Name(ImpactKind.Table), Does.StartWith("TableBounce"));
                foreach (ImpactKind kind in new[] { ImpactKind.Net, ImpactKind.Other, ImpactKind.Edge })
                    Assert.That(Name(kind), Is.EqualTo("BallHit"), $"{kind} at {speed}");

                string Name(ImpactKind kind)
                {
                    Assert.That(selector.TrySelect(kind, speed, out BallSound sound), Is.True);
                    return sound.Clip.name;
                }
            }
        }

        [Test]
        public void Sound_and_haptics_use_the_same_strength_rule()
        {
            Object audio = new SerializedObject(Component<BallImpactAudio>("Ball")).FindProperty("_strength").objectReferenceValue;
            Object haptics = new SerializedObject(Component<PaddleHaptics>("Paddle")).FindProperty("_strength").objectReferenceValue;

            Assert.That(audio, Is.Not.Null.And.SameAs(haptics));
        }

        static T Component<T>(string prefab) where T : Component =>
            AssetDatabase.LoadAssetAtPath<GameObject>($"Assets/_Project/Prefabs/Equipment/{prefab}.prefab").GetComponentInChildren<T>(true);

        AudioClip Played(ImpactKind kind, float speed)
        {
            Assert.That(_selector.TrySelect(kind, speed, out BallSound sound), Is.True);
            return sound.Clip;
        }

        AudioClip Clip()
        {
            AudioClip clip = AudioClip.Create("take", 16, 1, 44100, false);
            _created.Add(clip);
            return clip;
        }

        AudioClip Assign(string layer, int takes = 1)
        {
            var serialized = new SerializedObject(_sounds);
            SerializedProperty array = serialized.FindProperty(layer);
            array.arraySize = takes;
            AudioClip first = null;
            for (int i = 0; i < takes; i++)
            {
                AudioClip clip = Clip();
                first ??= clip;
                array.GetArrayElementAtIndex(i).objectReferenceValue = clip;
            }
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return first;
        }
    }
}
