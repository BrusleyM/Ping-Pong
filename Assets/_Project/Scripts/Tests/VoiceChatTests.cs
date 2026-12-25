using NUnit.Framework;
using PingPong.Core;
using PingPong.Presentation;
using UnityEditor;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class VoiceChatTests
    {
        const string UiLayer = "Assets/_Project/Prefabs/Levels/Game/UI.prefab";
        const string OnlineSettingsAsset = "Assets/_Project/Settings/OnlineSettings.asset";

        VoiceControls _voice;

        [SetUp]
        public void AllowTheMicrophone()
        {
            _voice = new VoiceControls();
            _voice.AllowMicrophone(true);
        }

        [Test]
        public void My_voice_is_sent_only_when_the_microphone_is_allowed_and_not_muted()
        {
            Assert.That(new VoiceControls().SendsMyVoice, Is.False);
            Assert.That(_voice.SendsMyVoice, Is.True);

            _voice.ToggleMicrophone();

            Assert.That(_voice.SendsMyVoice, Is.False);
        }

        [Test]
        public void A_muted_friend_is_never_shown_as_talking()
        {
            _voice.HearPeer(true);
            Assert.That(MatchText.VoiceStatus(_voice), Is.EqualTo("Talking"));

            _voice.TogglePeer();

            Assert.That(_voice.PeerIsTalking, Is.False);
            Assert.That(MatchText.VoiceStatus(_voice), Is.EqualTo("Muted"));
        }

        [Test]
        public void Listeners_hear_about_changes_and_not_about_repeats()
        {
            int changes = 0;
            _voice.Changed += () => changes++;

            _voice.HearPeer(true);
            _voice.HearPeer(true);

            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void A_new_friend_is_heard_again_while_my_microphone_stays_as_i_left_it()
        {
            _voice.ToggleMicrophone();
            _voice.TogglePeer();
            _voice.HearPeer(true);

            _voice.ForgetPeer();

            Assert.That(_voice.PeerMuted, Is.False);
            Assert.That(_voice.PeerIsTalking, Is.False);
            Assert.That(_voice.MicrophoneMuted, Is.True);
        }

        [Test]
        public void The_microphone_button_says_what_is_happening_to_my_voice()
        {
            Assert.That(MenuText.Microphone(new VoiceControls()), Is.EqualTo("Mic: not allowed"));
            Assert.That(MenuText.Microphone(_voice), Is.EqualTo("Mic: ON"));

            _voice.ToggleMicrophone();

            Assert.That(MenuText.Microphone(_voice), Is.EqualTo("Mic: OFF"));
        }

        [TestCase("_microphone", "Microphone")]
        [TestCase("_friendVoice", "FriendVoice")]
        public void The_pause_menu_is_wired_to_its_voice_button(string field, string button)
        {
            var ui = AssetDatabase.LoadAssetAtPath<GameObject>(UiLayer);
            var presenter = ui.GetComponentInChildren<PauseMenuPresenter>(true);

            var wired = new SerializedObject(presenter).FindProperty(field).objectReferenceValue as Component;

            Assert.That(wired, Is.Not.Null);
            Assert.That(wired.name, Is.EqualTo(button));
        }

        [Test]
        public void An_online_session_records_nothing_until_the_microphone_is_allowed()
        {
            var settings = new SerializedObject(AssetDatabase.LoadMainAssetAtPath(OnlineSettingsAsset));
            var session = settings.FindProperty("_sessionPrefab").objectReferenceValue as Component;
            Assert.That(session, Is.Not.Null);

            var recorder = new SerializedObject(session).FindProperty("_recorder").objectReferenceValue;

            var serialized = new SerializedObject(recorder);
            Assert.That(serialized.FindProperty("recordingEnabled").boolValue, Is.False);
            Assert.That(serialized.FindProperty("recordWhenJoined").boolValue, Is.False);
        }
    }
}
