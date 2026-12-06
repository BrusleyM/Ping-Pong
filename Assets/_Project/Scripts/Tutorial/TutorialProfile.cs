using UnityEngine;

namespace PingPong.Tutorial
{
    [CreateAssetMenu(fileName = "TutorialProfile", menuName = "Ping Pong/Tutorial Profile")]
    public sealed class TutorialProfile : ScriptableObject
    {
        [Tooltip("How long the closing message stays, seconds.")]
        [SerializeField, Min(0f)] private float _finishedSeconds = 3f;

        [Tooltip("How long a lesson stays up when the player already did its shot, so its rule can be read, seconds.")]
        [SerializeField, Min(0f)] private float _lessonMinimumSecondsWhenAlreadyDone = 2.5f;

        [Tooltip("Points either side needs to end the practice game.")]
        [SerializeField, Min(1)] private int _practicePoints = 3;

        public int PracticePoints => _practicePoints;
        public TutorialTiming Timing => new TutorialTiming(_finishedSeconds, _lessonMinimumSecondsWhenAlreadyDone);
    }
}
