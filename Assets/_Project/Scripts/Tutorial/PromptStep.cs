using System;
using Framework.Sequencing;

namespace PingPong.Tutorial
{
    public sealed class PromptStep : StepBase
    {
        private readonly string _text;
        private readonly ITutorialCues _cues;
        private readonly IStepCondition _condition;
        private readonly float _seconds;
        private readonly TableZones? _zones;
        private readonly bool _offersContinue;
        private readonly StepNumbering _numbering;
        private readonly int _number;
        private float _elapsedSeconds;

        private PromptStep(string name, string text, ITutorialCues cues, IStepCondition condition, float seconds, TableZones? zones, bool offersContinue, StepNumbering numbering) : base(name)
        {
            _text = text;
            _cues = cues;
            _condition = condition;
            _seconds = seconds;
            _zones = zones;
            _offersContinue = offersContinue;
            _numbering = numbering;
            _number = numbering.Claim();
        }

        public static PromptStep ForSeconds(string text, ITutorialCues cues, StepNumbering numbering, float seconds)
        {
            return new PromptStep(NameOf(text), text, cues, null, seconds, null, false, numbering);
        }

        public static PromptStep UntilContinued(string text, ITutorialCues cues, StepNumbering numbering, IStepCondition continued)
        {
            return new PromptStep(NameOf(text), text, cues, continued, 0f, null, true, numbering);
        }

        public static PromptStep UntilSatisfied(string text, ITutorialCues cues, StepNumbering numbering, IStepCondition condition)
        {
            return new PromptStep(NameOf(text), text, cues, condition, 0f, null, false, numbering);
        }

        public static PromptStep UntilSatisfiedOnZones(string text, ITutorialCues cues, StepNumbering numbering, IStepCondition condition, TableZones zones)
        {
            return new PromptStep(NameOf(text), text, cues, condition, 0f, zones, false, numbering);
        }

        private static string NameOf(string text)
        {
            return "Prompt: " + text;
        }

        protected override void OnEnter()
        {
            _elapsedSeconds = 0f;
            _cues.ShowPrompt(_text, _numbering.PositionOf(_number));

            if (_zones.HasValue)
            {
                _cues.ShowZones(_zones.Value);
            }

            if (_condition is IShotMisses misses)
            {
                misses.Missed += _cues.FlagWrong;
            }

            if (_offersContinue)
            {
                _cues.ShowContinue();
            }

            if (_condition != null)
            {
                _condition.Satisfied += Finish;
                _condition.Arm();
            }
            else if (_seconds <= 0f)
            {
                Finish();
            }
        }

        protected override void OnAdvance(float deltaSeconds)
        {
            if (_condition != null)
            {
                return;
            }

            _elapsedSeconds += deltaSeconds;
            if (_elapsedSeconds >= _seconds)
            {
                Finish();
            }
        }

        protected override void OnExit(ExitReason reason)
        {
            if (_condition is IShotMisses misses)
            {
                misses.Missed -= _cues.FlagWrong;
            }

            if (_condition != null)
            {
                _condition.Satisfied -= Finish;
                _condition.Disarm();
            }

            if (_zones.HasValue)
            {
                _cues.HideZones();
            }

            _cues.HidePrompt();
        }
    }
}
