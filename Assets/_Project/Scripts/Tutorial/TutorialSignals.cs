using Framework.Sequencing;

namespace PingPong.Tutorial
{
    public sealed class TutorialSignals
    {
        public TutorialSignals(IStepCondition paddleHeld, IStepCondition ballHit, IStepCondition returnLanded, IStepCondition practiceFinished)
        {
            PaddleHeld = paddleHeld;
            BallHit = ballHit;
            ReturnLanded = returnLanded;
            PracticeFinished = practiceFinished;
        }

        public IStepCondition PaddleHeld { get; }
        public IStepCondition BallHit { get; }
        public IStepCondition ReturnLanded { get; }
        public IStepCondition PracticeFinished { get; }
    }
}
