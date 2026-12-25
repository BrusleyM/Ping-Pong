using PingPong.Core;
using UnityEngine.Android;

namespace PingPong.Platform.Online
{
    public sealed class MicrophonePermission
    {
        bool _asked;

        public void Grant(VoiceControls voice)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            bool allowed = Permission.HasUserAuthorizedPermission(Permission.Microphone);
            voice.AllowMicrophone(allowed);
            if (allowed || _asked) return;
            _asked = true;
            var answer = new PermissionCallbacks();
            answer.PermissionGranted += _ => voice.AllowMicrophone(true);
            Permission.RequestUserPermission(Permission.Microphone, answer);
#else
            _asked = true;
            voice.AllowMicrophone(true);
#endif
        }
    }
}
