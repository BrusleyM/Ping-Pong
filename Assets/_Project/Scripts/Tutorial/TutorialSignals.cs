using System;
using Framework.Sequencing;

namespace PingPong.Tutorial
{
    public sealed class TutorialSignals
    {
        private readonly Action _observe;
        private readonly Action _stopObserving;

        public TutorialSignals(IStepCondition continued, IStepCondition backToMenu, IStepCondition paddleHeld, IStepCondition serveLanded, IStepCondition returnLanded, IStepCondition practiceFinished, Action observe = null, Action stopObserving = null)
        {
            Continued = continued;
            BackToMenu = backToMenu;
            PaddleHeld = paddleHeld;
            ServeLanded = serveLanded;
            ReturnLanded = returnLanded;
            PracticeFinished = practiceFinished;
            _observe = observe;
            _stopObserving = stopObserving;
        }

        public IStepCondition Continued { get; }
        public IStepCondition BackToMenu { get; }
        public IStepCondition PaddleHeld { get; }
        public IStepCondition ServeLanded { get; }
        public IStepCondition ReturnLanded { get; }
        public IStepCondition PracticeFinished { get; }

        public void Observe() => _observe?.Invoke();

        public void StopObserving() => _stopObserving?.Invoke();
    }
}
