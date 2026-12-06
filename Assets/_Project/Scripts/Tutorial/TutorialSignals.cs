using Framework.Sequencing;

namespace PingPong.Tutorial
{
    public sealed class TutorialSignals
    {
        public TutorialSignals(IStepCondition paddleHeld, IStepCondition ballHit, IStepCondition practiceFinished)
        {
            PaddleHeld = paddleHeld;
            BallHit = ballHit;
            PracticeFinished = practiceFinished;
        }

        public IStepCondition PaddleHeld { get; }
        public IStepCondition BallHit { get; }
        public IStepCondition PracticeFinished { get; }
    }
}
