using NUnit.Framework;
using PingPong.Gameplay;

namespace PingPong.Tests
{
    public class FirstRunTutorialTests
    {
        [Test]
        public void A_player_without_a_profile_is_not_sent_to_the_tutorial()
        {
            Assert.IsFalse(FirstRunTutorial.IsDue(false, new GameSettings()));
        }

        [Test]
        public void A_player_with_a_profile_who_was_never_offered_the_tutorial_is_sent_to_it()
        {
            Assert.IsTrue(FirstRunTutorial.IsDue(true, new GameSettings()));
        }

        [Test]
        public void A_player_who_was_already_offered_the_tutorial_is_not_sent_to_it_again()
        {
            Assert.IsFalse(FirstRunTutorial.IsDue(true, new GameSettings { TutorialOffered = true }));
        }

        [Test]
        public void Marking_the_tutorial_offered_is_saved_for_the_next_launch()
        {
            var store = new InMemoryStore<GameSettings>();

            FirstRunTutorial.MarkOffered(new SettingsService(store));

            Assert.IsFalse(FirstRunTutorial.IsDue(true, new SettingsService(store).Current));
        }
    }
}
