using System.Collections.Generic;
using Photon.Voice.Fusion;
using Photon.Voice.Unity;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Platform.Online
{
    public sealed class OnlineVoiceRig : MonoBehaviour
    {
        [SerializeField] FusionVoiceClient _client;
        [SerializeField] Recorder _recorder;

        readonly List<Speaker> _speakers = new List<Speaker>();
        VoiceControls _controls;

        void Awake() => _client.SpeakerLinked += Remember;

        public void Bind(VoiceControls controls)
        {
            _controls = controls;
            _controls.Changed += Apply;
            Apply();
        }

        void Update()
        {
            if (_controls == null) return;
            _speakers.RemoveAll(speaker => speaker == null);
            _controls.HearPeer(_speakers.Exists(speaker => speaker.IsPlaying));
        }

        public void Release()
        {
            if (_controls == null) return;
            _controls.Changed -= Apply;
            _controls.HearPeer(false);
            _controls = null;
            if (_recorder != null) _recorder.RecordingEnabled = false;
        }

        void OnDestroy()
        {
            if (_client != null) _client.SpeakerLinked -= Remember;
            Release();
        }

        void Remember(Speaker speaker)
        {
            _speakers.Add(speaker);
            Mute(speaker);
        }

        void Apply()
        {
            _recorder.TransmitEnabled = _controls.SendsMyVoice;
            _recorder.RecordingEnabled = _controls.MicrophoneAllowed;
            foreach (Speaker speaker in _speakers)
                if (speaker != null) Mute(speaker);
        }

        void Mute(Speaker speaker)
        {
            if (_controls != null && speaker.TryGetComponent(out AudioSource source)) source.mute = _controls.PeerMuted;
        }
    }
}
