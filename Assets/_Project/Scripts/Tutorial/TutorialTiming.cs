namespace PingPong.Tutorial
{
    public readonly struct TutorialTiming
    {
        public TutorialTiming(float finishedSeconds, float lessonMinimumSecondsWhenAlreadyDone)
        {
            FinishedSeconds = finishedSeconds;
            LessonMinimumSecondsWhenAlreadyDone = lessonMinimumSecondsWhenAlreadyDone;
        }

        public float FinishedSeconds { get; }
        public float LessonMinimumSecondsWhenAlreadyDone { get; }
    }
}
