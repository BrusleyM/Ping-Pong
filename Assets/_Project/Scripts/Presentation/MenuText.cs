using PingPong.Core;

namespace PingPong.Presentation
{
    /// <summary>Every player-facing string on the mode menu, in one place (and testable without a scene).</summary>
    public static class MenuText
    {
        public const string Solo = "Solo vs AI";
        public const string Online = "Online";
        public const string OnlineUnavailable = "Online (coming soon)";
        public const string Restart = "Restart";
        public const string PlayAgain = "Play again";
        public const string PlayTheComputer = "Play the computer";
        public const string FriendDisconnected = "Friend disconnected";
        public const string MatchOver = "MATCH OVER";
        public const string WaitingForAPlayer = "Waiting for a player";
        public const string WaitingForTheOtherPlayer = "Waiting...";
        public const string DifferentVersions = "Different game versions";
        public const string ReplayTutorial = "Replay tutorial";
        public const string Close = "Close";
        public const string Hint = "Menu button opens and closes this menu";
        public const string TutorialComingSoon = "The tutorial is coming soon!";
        public const string OnlineComingSoon = "Online play is coming soon!";
        public const string FriendNeedsTheNetwork = "Playing with a friend needs the network layer.";
        public const string ProfileSaved = "Profile saved!";

        public static readonly string[] ToastMessages = { TutorialComingSoon, OnlineComingSoon, FriendNeedsTheNetwork, ProfileSaved };

        /// <summary>A difficulty button; the level being played is marked.</summary>
        public static string Level(string name, bool current) => current ? $"<b>> {name} <</b>" : name;

        public static string HitMode(bool physics) => physics ? "Hits: Physics" : "Hits: Script";
        public static string Passthrough(bool on) => on ? "Passthrough: On" : "Passthrough: Off";

        public static string FriendDisconnectedHeading => FriendDisconnected.ToUpperInvariant();

        public static string WaitingHeading(string room) => $"{WaitingForAPlayer} - {room}".ToUpperInvariant();

        public static string WaitingForTheirAnswer(string friend) => $"WAITING FOR {friend}".ToUpperInvariant();

        public static string WantsARematch(string friend) => $"{friend} wants a rematch".ToUpperInvariant();

        public static string RoomLabel(string room, bool sameBuild) => sameBuild ? room : $"{room} - other version";

        public static string UpdateBothHeadsets(string mine, string theirs) =>
            $"update both headsets (yours {mine}, theirs {(theirs.Length > 0 ? theirs : "older")})";

        public static string LobbyEyebrow(PlayVenue venue) => venue == PlayVenue.Online ? "ONLINE" : "SAME WI-FI";

        public static string LobbyTitle(PlayVenue venue) => venue == PlayVenue.Online ? "Find a match" : "Play a friend";

        public static string LobbyHint(PlayVenue venue) =>
            venue == PlayVenue.Online ? "Host a room, join one, or enter a code." : "Host a room, or join one nearby.";

        public static string RoomsHeading(PlayVenue venue) => venue == PlayVenue.Online ? "OPEN ROOMS" : "ROOMS NEARBY";

        public static string HostingEyebrow(PlayVenue venue, bool isPrivate)
        {
            if (venue == PlayVenue.Local)
            {
                return "HOSTING ON SAME WI-FI";
            }

            return isPrivate ? "HOSTING A PRIVATE ROOM" : "HOSTING ONLINE";
        }

        public static string HostingHint(PlayVenue venue, bool isPrivate)
        {
            if (venue == PlayVenue.Local)
            {
                return "Your friend picks this room";
            }

            return isPrivate ? "Give your friend this code" : "Anyone can join from the room list";
        }

        public static string CannotHostHint(PlayVenue venue) =>
            venue == PlayVenue.Online ? "check your internet connection" : "check the Wi-Fi";

        public static string CannotJoinHint(PlayVenue venue) =>
            venue == PlayVenue.Online ? "check the room and your internet connection" : "check the room and the Wi-Fi";

        public static string CannotJoinByCodeHint => "check the code, your internet and both game versions";

        public static string CodeSlots(string digits) =>
            string.Join(" ", digits.PadRight(RoomCode.Length, '_').ToCharArray());

        public static string Microphone(VoiceControls voice) =>
            !voice.MicrophoneAllowed ? "Mic: not allowed" : voice.MicrophoneMuted ? "Mic: OFF" : "Mic: ON";

        public static string FriendVoice(VoiceControls voice) => voice.PeerMuted ? "Friend: muted" : "Friend: heard";

        public static string PauseEyebrow(bool canPause) => canPause ? "TAKE A BREAK" : "ONLINE MATCH";
        public static string PauseHeading(bool canPause) => canPause ? "Paused" : "Match still running";

        public static string OnlineButton(bool available) => available ? Online : OnlineUnavailable;
    }
}
