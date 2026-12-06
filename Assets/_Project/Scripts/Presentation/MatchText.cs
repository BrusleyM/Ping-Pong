using PingPong.Core;
using PingPong.Gameplay;

namespace PingPong.Presentation
{
    /// <summary>
    /// Every player-facing string about the match, in one place (and testable without a scene).
    /// Scores and names are always from the local player's point of view.
    /// </summary>
    public static class MatchText
    {
        public const string PlayerBoardName = "PLAYER";
        public const string AiBoardName = "AI";
        public const string OpponentBoardName = "OPPONENT";
        public const string ServeMarker = "SERVE";

        static readonly string[] SmallNumbers = BuildNumbers(31);

        /// <summary>A score as text. 0 to 30 come from a table, so showing a score allocates nothing.</summary>
        public static string Number(int n) => n >= 0 && n < SmallNumbers.Length ? SmallNumbers[n] : n.ToString();

        static string[] BuildNumbers(int count)
        {
            var numbers = new string[count];
            for (int i = 0; i < count; i++) numbers[i] = i.ToString();
            return numbers;
        }

        public static string BoardName(Side side, Side local, GameMode mode, string friend = null) =>
            side == local ? PlayerBoardName : mode == GameMode.Solo ? AiBoardName : friend?.ToUpperInvariant() ?? OpponentBoardName;

        public static string VoiceStatus(VoiceControls voice) =>
            voice == null ? string.Empty : voice.PeerMuted ? "Muted" : voice.PeerIsTalking ? "Talking" : string.Empty;

        public static string OpponentName(GameMode mode, string aiLevelName, string friend = null) =>
            mode == GameMode.Solo && !string.IsNullOrEmpty(aiLevelName) ? $"AI ({aiLevelName})" : friend ?? "Opponent";

        public static string PointTitle(Side winner, Side local, GameMode mode, string friend = null) =>
            winner == local ? "You score" : $"{(mode == GameMode.Solo ? AiBoardName : friend ?? "Opponent")} scores";

        public static string Result(bool won, string friend) =>
            won ? "You win!" : friend != null ? $"{friend} wins!" : "You lose";

        public const string Let = "Let - serve again";

        public const string YourServe = "Your serve";

        public static string Game(Side winner, Side local, string opponentName) =>
            winner == local ? "You win!" : $"{opponentName} wins!";

        public static string Describe(PointReason reason) => reason switch
        {
            PointReason.ServeMissedOwnSide => "serve must bounce on your side first",
            PointReason.ServeBouncedTwiceOnOwnSide => "serve bounced twice on the server's side",
            PointReason.ServeFault => "fault",
            PointReason.BouncedOnOwnSide => "bounced on own side",
            PointReason.DoubleBounce => "double bounce",
            PointReason.DoubleHit => "double hit",
            PointReason.Volley => "volley over the table",
            PointReason.Long => "long",
            PointReason.NotReturned => "not returned",
            PointReason.Out => "out",
            _ => "",
        };
    }
}
