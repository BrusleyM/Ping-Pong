using PingPong.Core;
using UnityEngine;

namespace PingPong.Platform.Online
{
    [CreateAssetMenu(menuName = "Ping Pong/Online Settings", fileName = "OnlineSettings")]
    public sealed class OnlineSettings : ScriptableObject
    {
        [SerializeField] string _region = "za";
        [SerializeField, Min(0.5f)] float _reopenRetrySeconds = 2f;
        [SerializeField, Min(1f)] float _latencyReportSeconds = 5f;

        [SerializeField, Min(0f)] float _lateReturnMargin = 0.12f;
        [SerializeField, Min(0f)] float _longestLateReturn = 0.4f;
        [SerializeField] OnlineVoiceRig _sessionPrefab;

        public string Region => _region;
        public OnlineVoiceRig SessionPrefab => _sessionPrefab;
        public float ReopenRetrySeconds => _reopenRetrySeconds;
        public float LatencyReportSeconds => _latencyReportSeconds;

        public float LateReturnSeconds(double roundTrip) => LateReturnWindow.Seconds(roundTrip, _lateReturnMargin, _longestLateReturn);
    }
}
