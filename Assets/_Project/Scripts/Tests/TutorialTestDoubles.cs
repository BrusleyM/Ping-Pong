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

        public void ShowPrompt(string text) => Journal.Add($"show {text}");

        public void HidePrompt() => Journal.Add("hide");

        public void ShowReturnZone() => Journal.Add("zone on");

        public void HideReturnZone() => Journal.Add("zone off");
    }

    internal sealed class TutorialScenario
    {
        public TutorialScenario()
        {
            PaddleHeld = new TestSignal();
            BallHit = new TestSignal();
            ReturnLanded = new TestSignal();
            PracticeFinished = new TestSignal();
            Cues = new RecordingCues();
            Signals = new TutorialSignals(PaddleHeld.Condition, BallHit.Condition, ReturnLanded.Condition, PracticeFinished.Condition);
            Timing = new TutorialTiming(1f, 2f, 4f, 3f);
        }

        public TestSignal PaddleHeld { get; }
        public TestSignal BallHit { get; }
        public TestSignal ReturnLanded { get; }
        public TestSignal PracticeFinished { get; }
        public RecordingCues Cues { get; }
        public TutorialSignals Signals { get; }
        public TutorialTiming Timing { get; }
        public int PracticePoints => 3;

        public Framework.Sequencing.SequenceRunner BuildRunner() => TutorialPlan.Build(Signals, Cues, Timing, PracticePoints);
    }
}
