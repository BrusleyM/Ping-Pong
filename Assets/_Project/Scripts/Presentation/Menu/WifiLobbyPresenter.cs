using System;
using System.Collections.Generic;
using PingPong.Core;
using PingPong.Gameplay;
using TMPro;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class WifiLobbyPresenter : MonoBehaviour
    {
        private const int MostRooms = 4;

        [SerializeField] private MenuScreenSwitcher _switcher;
        [SerializeField] private Seam<ISceneLoader> _loader;
        [SerializeField] private PopButton _host;
        [SerializeField] private PopButton _roomTemplate;
        [SerializeField] private TMP_Text _noRooms;
        [SerializeField] private TMP_Text _hostingRoom;
        [SerializeField] private PopButton _cancelHosting;
        [SerializeField] private TMP_Text _statusTitle;
        [SerializeField] private TMP_Text _statusDetail;
        [SerializeField] private PopButton _statusPrimary;
        [SerializeField] private PopButton _statusBack;

        private readonly List<PopButton> _roomButtons = new List<PopButton>();
        private INetworkMatch _subscribed;
        private RoomAnnouncement _lastRoom;
        private OnlineRole _role;
        private Action _retry;

        private INetworkMatch Network => AppServices.Network;

        private void OnValidate()
        {
            Validation.Seam(_loader, nameof(_loader), this);
        }

        private void Awake()
        {
            _roomTemplate.gameObject.SetActive(false);
            _host.Activated += Host;
            _cancelHosting.Activated += Leave;
            _statusPrimary.Activated += () => _retry?.Invoke();
            _statusBack.Activated += Leave;
            _switcher.Entered += OnScreen;
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            Unsubscribe();
            if (Network != null)
            {
                Network.StopSearching();
            }
        }

        private void Subscribe()
        {
            if (_subscribed != null || Network == null)
            {
                return;
            }

            _subscribed = Network;
            _subscribed.RoomsChanged += RefreshRooms;
            _subscribed.PeerConnected += OnPeerConnected;
            _subscribed.Disconnected += OnDisconnected;
        }

        private void Unsubscribe()
        {
            if (_subscribed == null)
            {
                return;
            }

            _subscribed.RoomsChanged -= RefreshRooms;
            _subscribed.PeerConnected -= OnPeerConnected;
            _subscribed.Disconnected -= OnDisconnected;
            _subscribed = null;
        }

        private void OnScreen(MenuScreen screen)
        {
            Subscribe();
            if (Network == null)
            {
                return;
            }

            if (screen == MenuScreen.WifiLobby)
            {
                Network.Disconnect();
                Network.StartSearching();
                RefreshRooms();
            }
            else
            {
                Network.StopSearching();
            }
        }

        private void Host()
        {
            if (!Network.StartHost())
            {
                ShowHostFailed();
                return;
            }

            _role = OnlineRole.Host;
            _hostingRoom.text = Network.RoomName;
            MoveTo(MenuScreen.WifiHosting);
        }

        private void Join(RoomAnnouncement room)
        {
            if (!BuildGate.Matches(Network.Build, room.Build))
            {
                ShowStatus(MenuText.DifferentVersions, MenuText.UpdateBothHeadsets(Network.Build, room.Build), null, null);
                return;
            }

            _lastRoom = room;
            _role = OnlineRole.Client;
            if (!Network.StartClient(room.Address))
            {
                ShowJoinFailed();
                return;
            }

            ShowStatus("Connecting to " + room.Name, room.Address, null, null);
        }

        private void Leave()
        {
            Network.Disconnect();
            if (_switcher.Navigator.Current != MenuScreen.WifiLobby)
            {
                _switcher.Navigator.Back();
            }
        }

        private void OnPeerConnected()
        {
            var screen = _switcher.Navigator.Current;
            if (screen != MenuScreen.WifiHosting && screen != MenuScreen.WifiStatus)
            {
                return;
            }

            var loader = _loader.Value;
            if (loader.IsLoading)
            {
                return;
            }

            AppServices.PendingOnline = _role;
            loader.Load(SceneNames.PxGame);
        }

        private void OnDisconnected()
        {
            var screen = _switcher.Navigator.Current;
            if (screen == MenuScreen.WifiStatus)
            {
                ShowJoinFailed();
            }
            else if (screen == MenuScreen.WifiHosting)
            {
                ShowHostFailed();
            }
        }

        private void ShowStatus(string title, string detail, string primaryLabel, Action retry)
        {
            _statusTitle.text = title;
            _statusDetail.text = detail;
            _retry = retry;
            _statusPrimary.gameObject.SetActive(retry != null);
            if (retry != null)
            {
                _statusPrimary.GetComponentInChildren<TMP_Text>(true).text = primaryLabel;
            }

            _statusBack.GetComponentInChildren<TMP_Text>(true).text = retry != null ? "< Back" : "Cancel";
            MoveTo(MenuScreen.WifiStatus);
        }

        private void ShowHostFailed()
        {
            ShowStatus("Could not host", "check the Wi-Fi", "Try again", Host);
        }

        private void ShowJoinFailed()
        {
            ShowStatus("Could not connect", "check the room and the Wi-Fi", "Try again", () => Join(_lastRoom));
        }

        private void MoveTo(MenuScreen screen)
        {
            var navigator = _switcher.Navigator;
            if (navigator.Current == MenuScreen.WifiHosting || navigator.Current == MenuScreen.WifiStatus)
            {
                navigator.Replace(screen);
            }
            else
            {
                navigator.Go(screen);
            }
        }

        private void RefreshRooms()
        {
            foreach (var button in _roomButtons)
            {
                Destroy(button.gameObject);
            }

            _roomButtons.Clear();
            var rooms = Network != null ? Network.Rooms : (IReadOnlyList<RoomAnnouncement>)Array.Empty<RoomAnnouncement>();
            for (var i = 0; i < rooms.Count && i < MostRooms; i++)
            {
                var room = rooms[i];
                var button = Instantiate(_roomTemplate, _roomTemplate.transform.parent);
                button.name = "Room " + room.Name;
                button.GetComponentInChildren<TMP_Text>(true).text = MenuText.RoomLabel(room.Name, BuildGate.Matches(Network.Build, room.Build));
                button.gameObject.SetActive(true);
                button.Activated += () => Join(room);
                _roomButtons.Add(button);
            }

            _noRooms.gameObject.SetActive(_roomButtons.Count == 0);
        }
    }
}
