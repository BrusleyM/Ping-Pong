using Framework.Sequencing;

namespace PingPong.Tutorial
{
    public sealed class TutorialSignals
    {
        public TutorialSignals(IStepCondition continued, IStepCondition paddleHeld, IStepCondition serveLanded, IStepCondition returnLanded, IStepCondition practiceFinished)
        {
            Continued = continued;
            PaddleHeld = paddleHeld;
            ServeLanded = serveLanded;
            ReturnLanded = returnLanded;
            PracticeFinished = practiceFinished;
        }

        public IStepCondition Continued { get; }
        public IStepCondition PaddleHeld { get; }
        public IStepCondition ServeLanded { get; }
        public IStepCondition ReturnLanded { get; }
        public IStepCondition PracticeFinished { get; }
    }
}
