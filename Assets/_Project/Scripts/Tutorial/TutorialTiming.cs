namespace PingPong.Tutorial
{
    public readonly struct TutorialTiming
    {
        public TutorialTiming(float welcomeSeconds, float overviewSeconds, float ruleSeconds, float finishedSeconds)
        {
            WelcomeSeconds = welcomeSeconds;
            OverviewSeconds = overviewSeconds;
            RuleSeconds = ruleSeconds;
            FinishedSeconds = finishedSeconds;
        }

        public float WelcomeSeconds { get; }
        public float OverviewSeconds { get; }
        public float RuleSeconds { get; }
        public float FinishedSeconds { get; }
    }
}
