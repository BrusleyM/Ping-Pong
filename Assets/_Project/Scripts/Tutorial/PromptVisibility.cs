using PingPong.Core;

namespace PingPong.Tutorial
{
    public static class PromptVisibility
    {
        public static bool IsSuppressed(MatchPhase phase, bool bannerShowing)
        {
            return bannerShowing || phase == MatchPhase.Rally;
        }
    }
}
