using System;
using System.Collections.Generic;
using PingPong.Tutorial;

namespace PingPong.Tests
{
    internal sealed class TestSignal
    {
        private event Action Raised;

        public TestSignal()
        {
            Condition = new EventCondition(
                satisfy =>
                {
                    Raised += satisfy;
                    return () => Raised -= satisfy;
                },
                () => AlreadySatisfied);
        }

        public bool AlreadySatisfied { get; set; }
        public EventCondition Condition { get; }
        public int ListenerCount => Raised?.GetInvocationList().Length ?? 0;

        public void Raise() => Raised?.Invoke();
    }

    internal sealed class RecordingCues : ITutorialCues
    {
        public List<string> Journal { get; } = new List<string>();

        public List<StepPosition> Positions { get; } = new List<StepPosition>();

        public void ShowPrompt(string text, StepPosition position)
        {
            Journal.Add($"show {text}");
            Positions.Add(position);
        }

        public void HidePrompt() => Journal.Add("hide");

        public void ShowZones(TableZones zones) => Journal.Add($"zones on {zones}");

        public void HideZones() => Journal.Add("zones off");

        public void ShowContinue() => Journal.Add("continue");

        public void ShowBackToMenu() => Journal.Add("back to menu");

        public void FlagWrong(TableHalf half) => Journal.Add($"wrong {half}");
    }

    internal sealed class TutorialScenario
    {
        public TutorialScenario()
        {
            Continued = new TestSignal();
            BackToMenu = new TestSignal();
            PaddleHeld = new TestSignal();
            ServeLanded = new TestSignal();
            ReturnLanded = new TestSignal();
            PracticeFinished = new TestSignal();
            Cues = new RecordingCues();
            Timing = new TutorialTiming(2.5f);
            Signals = new TutorialSignals(Continued.Condition, BackToMenu.Condition, PaddleHeld.Condition, ServeLanded.Condition, ReturnLanded.Condition, PracticeFinished.Condition);
        }

        public TestSignal Continued { get; }
        public TestSignal BackToMenu { get; }
        public TestSignal PaddleHeld { get; }
        public TestSignal ServeLanded { get; }
        public TestSignal ReturnLanded { get; }
        public TestSignal PracticeFinished { get; }
        public RecordingCues Cues { get; }
        public TutorialSignals Signals { get; }
        public TutorialTiming Timing { get; }
        public int PracticePoints => 3;

        public Framework.Sequencing.SequenceRunner BuildRunner() => TutorialPlan.Build(Signals, Cues, Timing, PracticePoints);
    }
}
