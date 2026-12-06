namespace PingPong.Tutorial
{
    public readonly struct TutorialTiming
    {
        public TutorialTiming(float finishedSeconds)
        {
            FinishedSeconds = finishedSeconds;
        }

        public float FinishedSeconds { get; }
    }
}
