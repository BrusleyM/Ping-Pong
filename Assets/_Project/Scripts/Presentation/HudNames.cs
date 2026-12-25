using PingPong.Gameplay;

namespace PingPong.Presentation
{
    public static class HudNames
    {
        public static string OpponentLevel(UiTheme theme, GameModeController modes)
        {
            var ai = modes != null ? modes.AI : null;
            if (ai == null)
            {
                return null;
            }

            return theme != null ? theme.DifficultyAt(ai.Level, ai.LevelName).Name : ai.LevelName;
        }

        public static string OpponentLabel(UiTheme theme, GameModeController modes)
        {
            var ai = modes != null ? modes.AI : null;
            return ai == null ? null : WithStyle(OpponentLevel(theme, modes), ai.StyleName);
        }

        public static string WithStyle(string levelName, string styleName) =>
            string.IsNullOrEmpty(styleName) || string.IsNullOrEmpty(levelName) ? levelName : $"{levelName} · {styleName}";
    }
}
