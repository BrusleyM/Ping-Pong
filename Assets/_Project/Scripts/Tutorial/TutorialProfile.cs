using UnityEngine;

namespace PingPong.Tutorial
{
    [CreateAssetMenu(fileName = "TutorialProfile", menuName = "Ping Pong/Tutorial Profile")]
    public sealed class TutorialProfile : ScriptableObject
    {
        [Tooltip("How long the welcome message stays, seconds.")]
        [SerializeField, Min(0f)] private float _welcomeSeconds = 2.5f;
        [Tooltip("How long the overview message stays, seconds.")]
        [SerializeField, Min(0f)] private float _overviewSeconds = 3f;
        [Tooltip("How long each rule card stays, seconds.")]
        [SerializeField, Min(0f)] private float _ruleSeconds = 4f;
        [Tooltip("How long the closing message stays, seconds.")]
        [SerializeField, Min(0f)] private float _finishedSeconds = 3f;

        [Tooltip("Points either side needs to end the practice game.")]
        [SerializeField, Min(1)] private int _practicePoints = 3;

        public int PracticePoints => _practicePoints;
        public TutorialTiming Timing => new TutorialTiming(_welcomeSeconds, _overviewSeconds, _ruleSeconds, _finishedSeconds);
    }
}
