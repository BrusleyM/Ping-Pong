using PingPong.Core;
using PingPong.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PingPong.Presentation
{
    public sealed class MenuFlowPresenter : MonoBehaviour
    {
        [SerializeField] private MenuScreenSwitcher _switcher;
        [SerializeField] private ProfileScreenPresenter _profile;
        [SerializeField] private PopButton _tutorial;
        [SerializeField] private PopButton _online;
        [SerializeField] private PopButton _friend;
        [SerializeField] private PopButton _editProfile;
        [SerializeField] private PopButton _quit;
        [SerializeField] private TMP_Text _chipName;
        [SerializeField] private UiTheme _theme;
        [SerializeField] private Image _chipDot;
        [SerializeField] private ConfirmDialog _confirm;
        [SerializeField] private ToastPresenter _toast;
        [SerializeField] private Seam<ISceneLoader> _loader;

        private void OnValidate()
        {
            Validation.Seam(_loader, nameof(_loader), this);
        }

        private void Awake()
        {
            AppServices.PendingTutorial = false;
            _tutorial.Activated += PlayTutorial;
            _online.Locked = AppServices.NetworkAt(PlayVenue.Online) == null;
            _online.Activated += PlayOnline;
            _friend.Locked = AppServices.NetworkAt(PlayVenue.Local) == null;
            _online.Refused += () => _toast.Show(MenuText.OnlineComingSoon);
            _friend.Refused += () => _toast.Show(MenuText.FriendNeedsTheNetwork);
            _editProfile.Activated += OpenProfileEditor;
            _quit.Activated += AskToQuit;
            _profile.Saved += OnProfileSaved;
            _switcher.Entered += EnterScreen;
        }

        private void Start()
        {
            _switcher.Begin(StartingNavigator());
            RefreshChip();
            StartTutorialIfNeverOffered();
        }

        private static MenuNavigator StartingNavigator()
        {
            if (!AppServices.Profile.HasProfile)
            {
                return new MenuNavigator(MenuScreen.Profile);
            }

            var entry = AppServices.MenuEntry;
            AppServices.MenuEntry = null;
            return entry.HasValue ? MenuNavigator.Entering(entry.Value) : new MenuNavigator(MenuScreen.Main);
        }

        private void StartTutorialIfNeverOffered()
        {
            if (FirstRunTutorial.IsDue(AppServices.Profile.HasProfile, AppServices.Settings.Current))
            {
                PlayTutorial();
            }
        }

        private void PlayTutorial()
        {
            var loader = _loader.Value;
            if (loader.IsLoading)
            {
                return;
            }

            AppServices.PendingTutorial = true;
            loader.Load(SceneNames.Game);
            FirstRunTutorial.MarkOffered(AppServices.Settings);
        }

        private void PlayOnline()
        {
            if (_loader.Value.IsLoading)
            {
                return;
            }

            AppServices.PlayAt(PlayVenue.Online);
            _switcher.Navigator.Go(MenuScreen.Lobby);
        }

        private void OpenProfileEditor()
        {
            _switcher.Navigator.Go(MenuScreen.Profile);
        }

        private void OnProfileSaved()
        {
            RefreshChip();
            _toast.Show(MenuText.ProfileSaved);
            if (_switcher.Navigator.CanGoBack)
            {
                _switcher.Navigator.Back();
            }
            else
            {
                _switcher.Navigator.ResetTo(MenuScreen.Main);
            }

            StartTutorialIfNeverOffered();
        }

        private void AskToQuit()
        {
            _confirm.Open("Leave Ping Pong Mania?", "Your profile and settings are saved on this headset.", "Leave game", Application.Quit);
        }

        private void EnterScreen(MenuScreen screen)
        {
            if (screen == MenuScreen.Profile)
            {
                _profile.Open();
            }
            else if (screen == MenuScreen.ChooseWho)
            {
                AppServices.PlayAt(PlayVenue.Local);
            }
        }

        private void RefreshChip()
        {
            var profile = AppServices.Profile.Current;
            _chipName.text = profile != null ? profile.Nickname : "Loading…";
            if (profile != null)
            {
                _chipDot.color = _theme.ColourOf(profile.Team);
            }
        }
    }
}
