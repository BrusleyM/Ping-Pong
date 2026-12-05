using NUnit.Framework;
using PingPong.Core;
using PingPong.Gameplay;

namespace PingPong.Tests
{
    public sealed class PlayVenueTests
    {
        private INetworkMatch _previous;
        private FakeNetwork _local;
        private FakeNetwork _online;

        [SetUp]
        public void SetUp()
        {
            _previous = AppServices.Network;
            _local = new FakeNetwork();
            _online = new FakeNetwork();
            AppServices.OfferNetworks(_local, _online);
        }

        [TearDown]
        public void TearDown()
        {
            AppServices.WithdrawNetworks();
            AppServices.Network = _previous;
        }

        [Test]
        public void Local_play_is_chosen_until_the_player_picks_online()
        {
            Assert.AreSame(_local, AppServices.Network);
        }

        [Test]
        public void Switching_venue_disconnects_the_network_being_left()
        {
            AppServices.PlayAt(PlayVenue.Online);

            Assert.AreEqual(1, _local.Disconnects);
            Assert.AreEqual(0, _online.Disconnects);
        }

        [Test]
        public void Choosing_a_venue_switches_the_network_without_losing_the_other()
        {
            AppServices.PlayAt(PlayVenue.Online);
            Assert.AreSame(_online, AppServices.Network);

            AppServices.PlayAt(PlayVenue.Local);
            Assert.AreSame(_local, AppServices.Network);
            Assert.AreSame(_online, AppServices.NetworkAt(PlayVenue.Online));
        }
    }
}
