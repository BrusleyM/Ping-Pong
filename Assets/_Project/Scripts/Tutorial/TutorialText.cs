namespace PingPong.Tutorial
{
    public static class TutorialText
    {
        public const string Welcome = "Welcome to Ping Pong";
        public const string Overview = "Let's learn the rules";
        public const string GrabPaddle = "Press the grab button next to the paddle handle to pick it up";
        public const string ScoringRule = "First to 11 wins by 2. Serves change every 2 points";
        public const string ReturnLesson = "Let their ball bounce once on your side, then hit it back onto the lit zone";
        public const string ServeLesson = "Serve: let it bounce on your side first, then land it on theirs";
        public static string Practice(int points) => $"Practice game: first to {points} points wins";
        public const string Finished = "Congratulations, you completed the tutorial!";
    }
}
