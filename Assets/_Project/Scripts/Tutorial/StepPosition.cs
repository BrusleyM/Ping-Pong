namespace PingPong.Tutorial
{
    public readonly struct StepPosition
    {
        public StepPosition(int number, int total)
        {
            Number = number;
            Total = total;
        }

        public int Number { get; }
        public int Total { get; }

        public string Label => $"Step {Number} of {Total}";
    }
}
