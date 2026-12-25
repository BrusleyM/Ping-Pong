using NUnit.Framework;
using PingPong.Gameplay;

namespace PingPong.Tests
{
    public class SettingsServiceTests
    {
        private InMemoryStore<GameSettings> _store;
        private SettingsService _service;

        [SetUp]
        public void SetUp()
        {
            _store = new InMemoryStore<GameSettings>();
            _service = new SettingsService(_store);
        }

        [Test]
        public void Defaults_are_used_when_nothing_was_saved()
        {
            Assert.AreEqual(Hand.Right, _service.Current.DominantHand);
            Assert.AreEqual(1f, _service.Current.EffectsVolume);
        }

        [Test]
        public void The_tutorial_has_not_been_offered_before_anything_was_saved()
        {
            Assert.IsFalse(_service.Current.TutorialOffered);
        }

        [Test]
        public void Having_been_offered_the_tutorial_is_saved_and_survives_later_changes()
        {
            _service.Update(settings => settings.TutorialOffered = true);
            _service.Update(settings => settings.EffectsVolume = 0.5f);

            Assert.IsTrue(_service.Current.TutorialOffered);
            Assert.IsTrue(new SettingsService(_store).Current.TutorialOffered);
        }

        [Test]
        public void A_change_is_saved_and_announced_and_seen_by_the_next_launch()
        {
            GameSettings announced = null;
            _service.Changed += settings => announced = settings;

            _service.Update(settings => settings.DominantHand = Hand.Left);

            Assert.AreEqual(Hand.Left, announced.DominantHand);
            Assert.AreEqual(Hand.Left, new SettingsService(_store).Current.DominantHand);
        }

        [Test]
        public void A_seated_posture_is_saved_and_survives_later_changes()
        {
            _service.Update(settings => settings.Posture = PlayPosture.Seated);
            _service.Update(settings => settings.EffectsVolume = 0.5f);

            Assert.AreEqual(PlayPosture.Seated, new SettingsService(_store).Current.Posture);
        }

        [Test]
        public void An_unknown_saved_posture_falls_back_to_standing()
        {
            _service.Update(settings => settings.Posture = (PlayPosture)7);

            Assert.AreEqual(PlayPosture.Standing, _service.Current.Posture);
        }

        [Test]
        public void The_effects_volume_is_kept_between_zero_and_one()
        {
            _service.Update(settings => settings.EffectsVolume = 3f);
            Assert.AreEqual(1f, _service.Current.EffectsVolume);

            _service.Update(settings => settings.EffectsVolume = -1f);
            Assert.AreEqual(0f, _service.Current.EffectsVolume);
        }

        [Test]
        public void Having_no_dominant_hand_falls_back_to_right()
        {
            _service.Update(settings => settings.DominantHand = Hand.None);

            Assert.AreEqual(Hand.Right, _service.Current.DominantHand);
        }
    }
}
