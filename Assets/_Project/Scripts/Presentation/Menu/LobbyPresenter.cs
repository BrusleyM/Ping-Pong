using System;
using System.Collections.Generic;
using PingPong.Core;
using PingPong.Gameplay;
using TMPro;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class LobbyPresenter : MonoBehaviour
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
        [SerializeField] private TMP_Text _lobbyEyebrow;
        [SerializeField] private TMP_Text _lobbyTitle;
        [SerializeField] private TMP_Text _lobbyHint;
        [SerializeField] private TMP_Text _roomsHeading;
        [SerializeField] private PopButton _enterCode;
        [SerializeField] private PopButton _hostPublic;
        [SerializeField] private PopButton _hostPrivate;
        [SerializeField] private RoomCodePanel _codePanel;
        [SerializeField] private TMP_Text _hostingEyebrow;
        [SerializeField] private TMP_Text _hostingHint;

        private readonly List<PopButton> _roomButtons = new List<PopButton>();
        private INetworkMatch _subscribed;
        private OnlineRole _role;
        private Action _retry;
        private Action _hostAgain;
        private Action _joinAgain;
        private string _cannotJoinHint;

        private INetworkMatch Network => AppServices.Network;

        private void OnValidate()
        {
            Validation.Seam(_loader, nameof(_loader), this);
        }

        private void Awake()
        {
            _roomTemplate.gameObject.SetActive(false);
            _host.Activated += ChooseHowToHost;
            _enterCode.Activated += OpenCodeEntry;
            _hostPublic.Activated += HostForEveryone;
            _hostPrivate.Activated += HostForAFriend;
            _codePanel.Submitted += JoinByCode;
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
            if (_subscribed == Network)
            {
                return;
            }

            Unsubscribe();
            if (Network == null)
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

            if (screen == MenuScreen.Lobby)
            {
                DressLobby();
                Network.Disconnect();
                Network.StartSearching();
                RefreshRooms();
            }
            else
            {
                Network.StopSearching();
            }
        }

        private void DressLobby()
        {
            var venue = AppServices.Venue;
            _lobbyEyebrow.text = MenuText.LobbyEyebrow(venue);
            _lobbyTitle.text = MenuText.LobbyTitle(venue);
            _lobbyHint.text = MenuText.LobbyHint(venue);
            _roomsHeading.text = MenuText.RoomsHeading(venue);
            _enterCode.gameObject.SetActive(Network is IPrivateRoomHost);
        }

        private void ChooseHowToHost()
        {
            if (Network is IPrivateRoomHost)
            {
                MoveTo(MenuScreen.LobbyVisibility);
                return;
            }

            HostForEveryone();
        }

        private void HostForEveryone()
        {
            Host(Network.StartHost, false, HostForEveryone);
        }

        private void HostForAFriend()
        {
            Host(((IPrivateRoomHost)Network).StartPrivateHost, true, HostForAFriend);
        }

        private void Host(Func<bool> start, bool isPrivate, Action again)
        {
            _hostAgain = again;
            if (!start())
            {
                ShowHostFailed();
                return;
            }

            _role = OnlineRole.Host;
            _hostingRoom.text = Network.RoomName;
            _hostingEyebrow.text = MenuText.HostingEyebrow(AppServices.Venue, isPrivate);
            _hostingHint.text = MenuText.HostingHint(AppServices.Venue, isPrivate);
            MoveTo(MenuScreen.LobbyHosting);
        }

        private void OpenCodeEntry()
        {
            _codePanel.Clear();
            MoveTo(MenuScreen.LobbyCode);
        }

        private void Join(RoomAnnouncement room)
        {
            if (!BuildGate.Matches(Network.Build, room.Build))
            {
                ShowStatus(MenuText.DifferentVersions, MenuText.UpdateBothHeadsets(Network.Build, room.Build), null, null);
                return;
            }

            Connect(room.Address, "Connecting to " + room.Name, MenuText.CannotJoinHint(AppServices.Venue), () => Join(room));
        }

        private void JoinByCode(string code)
        {
            Connect(code, "Joining room " + code, MenuText.CannotJoinByCodeHint, () => JoinByCode(code));
        }

        private void Connect(string address, string title, string failureHint, Action again)
        {
            _joinAgain = again;
            _cannotJoinHint = failureHint;
            _role = OnlineRole.Client;
            if (!Network.StartClient(address))
            {
                ShowJoinFailed();
                return;
            }

            ShowStatus(title, string.Empty, null, null);
        }

        private void Leave()
        {
            Network.Disconnect();
            if (_switcher.Navigator.Current != MenuScreen.Lobby)
            {
                _switcher.Navigator.Back();
            }
        }

        private void OnPeerConnected()
        {
            var screen = _switcher.Navigator.Current;
            if (screen != MenuScreen.LobbyHosting && screen != MenuScreen.LobbyStatus)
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
            if (screen == MenuScreen.LobbyStatus)
            {
                ShowJoinFailed();
            }
            else if (screen == MenuScreen.LobbyHosting)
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
            MoveTo(MenuScreen.LobbyStatus);
        }

        private void ShowHostFailed()
        {
            ShowStatus("Could not host", MenuText.CannotHostHint(AppServices.Venue), "Try again", _hostAgain);
        }

        private void ShowJoinFailed()
        {
            ShowStatus("Could not connect", _cannotJoinHint, "Try again", _joinAgain);
        }

        private void MoveTo(MenuScreen screen)
        {
            var navigator = _switcher.Navigator;
            if (navigator.Current == MenuScreen.Lobby)
            {
                navigator.Go(screen);
            }
            else
            {
                navigator.Replace(screen);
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
