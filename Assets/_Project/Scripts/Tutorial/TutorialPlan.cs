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
                    .Then(PromptStep.UntilContinued(TutorialText.ServeRule, cues, numbering, signals.Continued))
                    .Then(PromptStep.UntilContinued(TutorialText.ReturnRule, cues, numbering, signals.Continued))
                    .Then(PromptStep.UntilContinued(TutorialText.ScoringRule, cues, numbering, signals.Continued)))
                .Stage(PlayStage, play => play
                    .Then(PromptStep.UntilSatisfiedOnZones(TutorialText.ServeLesson, cues, numbering, signals.ServeLanded, TableZones.BothHalves))
                    .Then(PromptStep.UntilSatisfiedOnZones(TutorialText.ReturnLesson, cues, numbering, signals.ReturnLanded, TableZones.OpponentHalf))
                    .Then(PromptStep.UntilSatisfied(TutorialText.Practice(practicePoints), cues, numbering, signals.PracticeFinished))
                    .Then(PromptStep.ForSeconds(TutorialText.Finished, cues, numbering, timing.FinishedSeconds)))
                .Build();
        }
    }
}
