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
            return Sequence.Named(Name)
                .Stage(IntroStage, intro => intro
                    .Then(PromptStep.ForSeconds(TutorialText.Welcome, cues, timing.WelcomeSeconds))
                    .Then(PromptStep.ForSeconds(TutorialText.Overview, cues, timing.OverviewSeconds)))
                .Stage(ControllersStage, controllers => controllers
                    .Then(PromptStep.UntilSatisfied(TutorialText.GrabPaddle, cues, signals.PaddleHeld)))
                .Stage(RulesStage, rules => rules
                    .Then(PromptStep.ForSeconds(TutorialText.ServeRule, cues, timing.RuleSeconds))
                    .Then(PromptStep.ForSeconds(TutorialText.ReturnRule, cues, timing.RuleSeconds))
                    .Then(PromptStep.ForSeconds(TutorialText.ScoringRule, cues, timing.RuleSeconds)))
                .Stage(PlayStage, play => play
                    .Then(PromptStep.UntilSatisfiedOnZones(TutorialText.ServeLesson, cues, signals.ServeLanded, TableZones.BothHalves))
                    .Then(PromptStep.UntilSatisfiedOnZones(TutorialText.ReturnLesson, cues, signals.ReturnLanded, TableZones.OpponentHalf))
                    .Then(PromptStep.UntilSatisfied(TutorialText.Practice(practicePoints), cues, signals.PracticeFinished))
                    .Then(PromptStep.ForSeconds(TutorialText.Finished, cues, timing.FinishedSeconds)))
                .Build();
        }
    }
}
