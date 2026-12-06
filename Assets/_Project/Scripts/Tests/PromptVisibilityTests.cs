using NUnit.Framework;
using PingPong.Core;
using PingPong.Tutorial;

namespace PingPong.Tests
{
    public sealed class PromptVisibilityTests
    {
        [Test]
        public void The_prompt_is_hidden_while_the_ball_is_in_a_rally()
        {
            Assert.That(PromptVisibility.IsSuppressed(MatchPhase.Rally, false), Is.True);
        }

        [Test]
        public void The_prompt_is_hidden_while_the_match_banner_is_up_in_any_phase()
        {
            Assert.That(PromptVisibility.IsSuppressed(MatchPhase.PointOver, true), Is.True);
            Assert.That(PromptVisibility.IsSuppressed(MatchPhase.Rally, true), Is.True);
            Assert.That(PromptVisibility.IsSuppressed(MatchPhase.WaitingForServe, true), Is.True);
        }

        [Test]
        public void The_prompt_shows_while_waiting_for_a_serve_with_no_banner()
        {
            Assert.That(PromptVisibility.IsSuppressed(MatchPhase.WaitingForServe, false), Is.False);
            Assert.That(PromptVisibility.IsSuppressed(MatchPhase.FreePlay, false), Is.False);
        }
    }
}
