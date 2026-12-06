namespace PingPong.Tutorial
{
    public readonly struct TutorialTiming
    {
        public TutorialTiming(float lessonMinimumSecondsWhenAlreadyDone)
        {
            LessonMinimumSecondsWhenAlreadyDone = lessonMinimumSecondsWhenAlreadyDone;
        }

        public float LessonMinimumSecondsWhenAlreadyDone { get; }
    }
}
