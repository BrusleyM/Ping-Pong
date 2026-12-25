using UnityEngine;

namespace PingPong.Gameplay
{
    public static class AppServices
    {
        private static ProfileService _profile;
        private static SettingsService _settings;

        public static ProfileService Profile => _profile ?? (_profile = new ProfileService(new JsonFileStore<PlayerProfile>(Application.persistentDataPath, "profile.json")));

        public static SettingsService Settings => _settings ?? (_settings = new SettingsService(new JsonFileStore<GameSettings>(Application.persistentDataPath, "settings.json")));

        public static TeamColour LocalTeam => Profile.Current != null ? Profile.Current.Team : TeamColour.Red;

        public static MatchRequest? PendingMatch { get; set; }

        public static PingPong.Core.INetworkMatch Network { get; set; }

        public static PingPong.Core.PlayVenue Venue { get; private set; }

        private static PingPong.Core.INetworkMatch _localNetwork;
        private static PingPong.Core.INetworkMatch _onlineNetwork;

        public static bool HasNetworks => _localNetwork != null || _onlineNetwork != null;

        public static PingPong.Core.INetworkMatch NetworkAt(PingPong.Core.PlayVenue venue) =>
            venue == PingPong.Core.PlayVenue.Online ? _onlineNetwork : _localNetwork;

        public static void OfferNetworks(PingPong.Core.INetworkMatch local, PingPong.Core.INetworkMatch online)
        {
            _localNetwork = local;
            _onlineNetwork = online;
            Venue = PingPong.Core.PlayVenue.Local;
            Network = local;
        }

        public static void WithdrawNetworks()
        {
            OfferNetworks(null, null);
        }

        public static void PlayAt(PingPong.Core.PlayVenue venue)
        {
            var next = NetworkAt(venue);
            if (Network != null && !ReferenceEquals(Network, next))
            {
                Network.StopSearching();
                Network.Disconnect();
            }

            Venue = venue;
            Network = next;
        }

        public static PingPong.Core.OnlineRole? PendingOnline { get; set; }

        public static bool PendingTutorial { get; set; }

        public static PingPong.Core.MenuScreen? MenuEntry { get; set; }

        public static void Replace(ProfileService profile, SettingsService settings)
        {
            _profile = profile;
            _settings = settings;
            PendingMatch = null;
            PendingOnline = null;
            PendingTutorial = false;
            MenuEntry = null;
        }
    }
}
