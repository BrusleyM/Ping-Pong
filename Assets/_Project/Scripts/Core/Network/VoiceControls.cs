using System;

namespace PingPong.Core
{
    public sealed class VoiceControls
    {
        bool _microphoneAllowed;
        bool _microphoneMuted;
        bool _peerMuted;
        bool _peerHeard;

        public event Action Changed;

        public bool MicrophoneAllowed => _microphoneAllowed;
        public bool MicrophoneMuted => _microphoneMuted;
        public bool PeerMuted => _peerMuted;
        public bool SendsMyVoice => _microphoneAllowed && !_microphoneMuted;
        public bool PeerIsTalking => _peerHeard && !_peerMuted;

        public void AllowMicrophone(bool allowed) => Set(ref _microphoneAllowed, allowed);

        public void ToggleMicrophone() => Set(ref _microphoneMuted, !_microphoneMuted);

        public void TogglePeer() => Set(ref _peerMuted, !_peerMuted);

        public void HearPeer(bool talking) => Set(ref _peerHeard, talking);

        public void ForgetPeer()
        {
            Set(ref _peerMuted, false);
            Set(ref _peerHeard, false);
        }

        void Set(ref bool field, bool value)
        {
            if (field == value) return;
            field = value;
            Changed?.Invoke();
        }
    }
}
