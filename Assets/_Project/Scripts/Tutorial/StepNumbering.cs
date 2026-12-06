namespace PingPong.Tutorial
{
    public sealed class StepNumbering
    {
        private int _claimed;

        public int Total => _claimed;

        public int Claim() => ++_claimed;

        public StepPosition PositionOf(int number) => new StepPosition(number, _claimed);
    }
}
