using Framework.Sequencing;

namespace PingPong.Tutorial
{
    public static class TutorialPlan
    {
        public const string Name = "Tutorial";
        public const string IntroStage = "Intro";
        public const string ControllersStage = "Controllers";
        public const string RulesStage = "Rules";
        public const string PlayStage = "Play";
        public const string FinishStage = "Finish";

        public static SequenceRunner Build(TutorialSignals signals, ITutorialCues cues, TutorialTiming timing, int practicePoints)
        {
            var numbering = new StepNumbering();
            return Sequence.Named(Name)
                .Stage(IntroStage, intro => intro
                    .Then(PromptStep.UntilContinued(TutorialText.Welcome, cues, numbering, signals.Continued))
                    .Then(PromptStep.UntilContinued(TutorialText.Overview, cues, numbering, signals.Continued)))
                .Stage(ControllersStage, controllers => controllers
                    .Then(PromptStep.UntilSatisfied(TutorialText.GrabPaddle, cues, numbering, signals.PaddleHeld)))
                .Stage(RulesStage, rules => rules
                    .Then(PromptStep.UntilSatisfiedOnZones(TutorialText.ServeLesson, cues, numbering, signals.ServeLanded, TableZones.BothHalves, timing.LessonMinimumSecondsWhenAlreadyDone))
                    .Then(PromptStep.UntilSatisfiedOnZones(TutorialText.ReturnLesson, cues, numbering, signals.ReturnLanded, TableZones.OpponentHalf, timing.LessonMinimumSecondsWhenAlreadyDone)))
                .Stage(PlayStage, play => play
                    .Then(PromptStep.UntilSatisfied(TutorialText.Practice(practicePoints), cues, numbering, signals.PracticeFinished)))
                .Stage(FinishStage, finish => finish
                    .Then(PromptStep.UntilContinued(TutorialText.ScoringRule, cues, numbering, signals.Continued))
                    .Then(PromptStep.UntilBackToMenu(TutorialText.Finished, cues, numbering, signals.BackToMenu)))
                .Build();
        }
    }
}
