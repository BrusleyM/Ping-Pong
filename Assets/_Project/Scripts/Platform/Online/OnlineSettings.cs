using UnityEngine;

namespace PingPong.Platform.Online
{
    [CreateAssetMenu(menuName = "Ping Pong/Online Settings", fileName = "OnlineSettings")]
    public sealed class OnlineSettings : ScriptableObject
    {
        [SerializeField] string _region = "za";
        [SerializeField, Min(0.5f)] float _reopenRetrySeconds = 2f;
        [SerializeField, Min(1f)] float _latencyReportSeconds = 5f;

        public string Region => _region;
        public float ReopenRetrySeconds => _reopenRetrySeconds;
        public float LatencyReportSeconds => _latencyReportSeconds;
    }
}
