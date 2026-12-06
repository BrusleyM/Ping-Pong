namespace PingPong.Gameplay
{
    public static class FirstRunTutorial
    {
        public static bool IsDue(bool hasProfile, GameSettings settings) => hasProfile && !settings.TutorialOffered;

        public static void MarkOffered(SettingsService settings) => settings.Update(current => current.TutorialOffered = true);
    }
}
