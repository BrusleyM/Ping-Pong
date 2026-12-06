namespace PingPong.Tutorial
{
    public static class TutorialText
    {
        public const string Welcome = "Welcome to Ping Pong";
        public const string Overview = "Let's learn the rules";
        public const string GrabPaddle = "Press the grab button next to the paddle handle to pick it up";
        public const string ServeRule = "Every serve bounces on your side first, then on theirs";
        public const string ReturnRule = "Let their ball bounce once on your side, then hit it back onto their side";
        public const string ScoringRule = "First to 11 wins by 2. Serves change every 2 points";
        public const string ReturnLesson = "Let it bounce on your side, then return it onto the lit zone";
        public const string ServeLesson = "Serve: hit the ball so it bounces on your side first, then lands on theirs";
        public static string Practice(int points) => $"Practice game: first to {points} points wins";
        public const string Finished = "You're ready. Have fun!";
    }
}
