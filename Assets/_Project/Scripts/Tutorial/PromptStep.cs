using System;
using Framework.Sequencing;

namespace PingPong.Tutorial
{
    public enum PromptButton
    {
        None,
        Continue,
        BackToMenu,
    }

    public sealed class PromptStep : StepBase
    {
        private readonly string _text;
        private readonly ITutorialCues _cues;
        private readonly IStepCondition _condition;
        private readonly TableZones? _zones;
        private readonly PromptButton _button;
        private readonly float _minimumSecondsWhenAlreadyDone;
        private readonly StepNumbering _numbering;
        private readonly int _number;
        private float _elapsedSeconds;
        private bool _arming;
        private bool _holdingAlreadyDone;

        private PromptStep(string name, string text, ITutorialCues cues, IStepCondition condition, TableZones? zones, PromptButton button, float minimumSecondsWhenAlreadyDone, StepNumbering numbering) : base(name)
        {
            _text = text;
            _cues = cues;
            _condition = condition;
            _zones = zones;
            _button = button;
            _minimumSecondsWhenAlreadyDone = minimumSecondsWhenAlreadyDone;
            _numbering = numbering;
            _number = numbering.Claim();
        }

        public static PromptStep UntilContinued(string text, ITutorialCues cues, StepNumbering numbering, IStepCondition continued)
        {
            return new PromptStep(NameOf(text), text, cues, continued, null, PromptButton.Continue, 0f, numbering);
        }

        public static PromptStep UntilBackToMenu(string text, ITutorialCues cues, StepNumbering numbering, IStepCondition backToMenu)
        {
            return new PromptStep(NameOf(text), text, cues, backToMenu, null, PromptButton.BackToMenu, 0f, numbering);
        }

        public static PromptStep UntilSatisfied(string text, ITutorialCues cues, StepNumbering numbering, IStepCondition condition)
        {
            return new PromptStep(NameOf(text), text, cues, condition, null, PromptButton.None, 0f, numbering);
        }

        public static PromptStep UntilSatisfiedOnZones(string text, ITutorialCues cues, StepNumbering numbering, IStepCondition condition, TableZones zones, float minimumSecondsWhenAlreadyDone)
        {
            return new PromptStep(NameOf(text), text, cues, condition, zones, PromptButton.None, minimumSecondsWhenAlreadyDone, numbering);
        }

        private static string NameOf(string text)
        {
            return "Prompt: " + text;
        }

        protected override void OnEnter()
        {
            _elapsedSeconds = 0f;
            _holdingAlreadyDone = false;
            _cues.ShowPrompt(_text, _numbering.PositionOf(_number));

            if (_zones.HasValue)
            {
                _cues.ShowZones(_zones.Value);
            }

            if (_condition is IShotMisses misses)
            {
                misses.Missed += _cues.FlagWrong;
            }

            switch (_button)
            {
                case PromptButton.Continue:
                    _cues.ShowContinue();
                    break;
                case PromptButton.BackToMenu:
                    _cues.ShowBackToMenu();
                    break;
            }

            _condition.Satisfied += OnConditionMet;
            _arming = true;
            try
            {
                _condition.Arm();
            }
            finally
            {
                _arming = false;
            }
        }

        private void OnConditionMet()
        {
            if (_holdingAlreadyDone)
            {
                return;
            }

            if (_arming && _minimumSecondsWhenAlreadyDone > 0f)
            {
                _holdingAlreadyDone = true;
                if (_condition is IShotMisses misses)
                {
                    misses.Missed -= _cues.FlagWrong;
                }

                return;
            }

            Finish();
        }

        protected override void OnAdvance(float deltaSeconds)
        {
            if (!_holdingAlreadyDone)
            {
                return;
            }

            _elapsedSeconds += deltaSeconds;
            if (_elapsedSeconds >= _minimumSecondsWhenAlreadyDone)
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

            _condition.Satisfied -= OnConditionMet;
            _condition.Disarm();

            if (_zones.HasValue)
            {
                _cues.HideZones();
            }

            _cues.HidePrompt();
        }
    }
}
