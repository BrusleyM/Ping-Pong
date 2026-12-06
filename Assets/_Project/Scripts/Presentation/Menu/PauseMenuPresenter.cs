using System.Collections;
using Framework;
using PingPong.Core;
using PingPong.Gameplay;
using TMPro;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class PauseMenuPresenter : MonoBehaviour
    {
        [SerializeField] private GameModeController _modes;
        [SerializeField] private MenuScreenSwitcher _switcher;
        [SerializeField] private GameObject _root;
        [SerializeField] private EyeHeightPlacer _placer;
        [SerializeField] private TMP_Text _pauseEyebrow;
        [SerializeField] private TMP_Text _pauseHeading;
        [SerializeField] private PopButton _resume;
        [SerializeField] private PopButton _restart;
        [SerializeField] private PopButton _passthrough;
        [SerializeField] private TMP_Text _passthroughState;
        [SerializeField] private PopButton _quitToMenu;
        [SerializeField] private PopButton _microphone;
        [SerializeField] private TMP_Text _microphoneState;
        [SerializeField] private PopButton _friendVoice;
        [SerializeField] private TMP_Text _friendVoiceState;
        [SerializeField] private PopButton _playAgain;
        [SerializeField] private TMP_Text _playAgainLabel;
        [SerializeField] private PopButton _changeDifficulty;
        [SerializeField] private PopButton _mainMenu;
        [SerializeField] private TMP_Text _resultEyebrow;
        [SerializeField] private TMP_Text _resultTitle;
        [SerializeField] private TMP_Text _resultScore;
        [SerializeField] private ConfirmDialog _confirm;
        [SerializeField] private Seam<ISceneLoader> _loader;
        [SerializeField, Min(0f)] private float _gameOverDelay = 2.5f;

        private Coroutine _gameOverOpen;
        private bool _resultIsIn;
        private bool _waitingForNewGame;

        public bool IsOpen => _root.activeSelf;

        private bool AnotherMenuOwnsTheScreen => _modes.IsMenuOpen && !IsOpen;

        private void OnValidate()
        {
            Validation.Require(_placer, "the eye height placer", this);
            Validation.Seam(_loader, nameof(_loader), this);
        }

        private void Awake()
        {
            _resume.Activated += Resume;
            _restart.Activated += RestartMatch;
            _playAgain.Activated += PlayAgain;
            _passthrough.Activated += TogglePassthrough;
            _quitToMenu.Activated += AskToQuit;
            _microphone.Activated += () => _modes.Voice?.ToggleMicrophone();
            _friendVoice.Activated += () => _modes.Voice?.TogglePeer();
            _mainMenu.Activated += () => GoToMenu(null);
            _changeDifficulty.Activated += () => GoToMenu(MenuScreen.ChooseDifficulty);
        }

        private void Start()
        {
            _switcher.Begin(new MenuNavigator(MenuScreen.Pause));
            _root.SetActive(false);
        }

        private void OnEnable()
        {
            _modes.MenuRequested += Toggle;
            _modes.GameEnded += OnGameEnded;
            _modes.OnlineEnded += OnOnlineEnded;
            _modes.MatchStarted += OnMatchStarted;
            _modes.PauseChanged += OnPauseChanged;
            _modes.RematchOfferChanged += OnRematchOfferChanged;
            _modes.VoiceChanged += RefreshVoice;
        }

        private void OnDisable()
        {
            _modes.MenuRequested -= Toggle;
            _modes.GameEnded -= OnGameEnded;
            _modes.OnlineEnded -= OnOnlineEnded;
            _modes.MatchStarted -= OnMatchStarted;
            _modes.PauseChanged -= OnPauseChanged;
            _modes.RematchOfferChanged -= OnRematchOfferChanged;
            _modes.VoiceChanged -= RefreshVoice;
        }

        public void Toggle()
        {
            if (AnotherMenuOwnsTheScreen)
            {
                return;
            }

            if (_waitingForNewGame || (_resultIsIn && !IsOpen))
            {
                CancelGameOverOpen();
                Open(MenuScreen.GameOver);
                return;
            }

            if (IsOpen)
            {
                Resume();
                return;
            }

            Open(MenuScreen.Pause);
            _modes.SetPaused(true);
        }

        public void Resume()
        {
            Close();
            _modes.SetPaused(false);
        }

        private void OnPauseChanged(bool paused)
        {
            if (AnotherMenuOwnsTheScreen)
            {
                return;
            }

            if (_resultIsIn || _waitingForNewGame)
            {
                return;
            }

            if (!paused)
            {
                Close();
            }
            else if (!IsOpen)
            {
                Open(MenuScreen.Pause);
            }
        }

        private void PlayAgain()
        {
            if (_modes.Mode == GameMode.Online && _resultIsIn && !_waitingForNewGame)
            {
                _modes.Restart();
                return;
            }

            RestartMatch();
        }

        private void OnRematchOfferChanged()
        {
            if (!_resultIsIn || _waitingForNewGame)
            {
                return;
            }

            var mine = _modes.RematchOfferedBy == _modes.LocalPlayer;
            var friend = _modes.OpponentNickname;
            Head(mine ? MenuText.WaitingForTheirAnswer(friend) : MenuText.WantsARematch(friend));
            OfferAfterMatch(mine ? MenuText.WaitingForTheOtherPlayer : MenuText.PlayAgain, false);
            if (!IsOpen && _gameOverOpen == null)
            {
                Open(MenuScreen.GameOver);
            }
        }

        public void Open(MenuScreen screen)
        {
            if (AnotherMenuOwnsTheScreen)
            {
                return;
            }

            _placer.Place();
            _root.SetActive(true);
            _modes.SetMenuOpen(true);
            _switcher.Navigator.ResetTo(screen);
            RefreshPassthrough();
            RefreshPauseHeadings();
            RefreshVoice();
        }

        public void Close()
        {
            _confirm.CloseNow();
            _root.SetActive(false);
            _modes.SetMenuOpen(false);
        }

        private void OnMatchStarted()
        {
            CancelGameOverOpen();
            if (_resultIsIn || _waitingForNewGame)
            {
                Close();
            }

            _resultIsIn = false;
            _waitingForNewGame = false;
        }

        private void OnGameEnded()
        {
            CancelGameOverOpen();
            WriteMatchResult();
            Head(MenuText.MatchOver);
            OfferAfterMatch(MenuText.PlayAgain, _modes.Mode == GameMode.Solo);
            _gameOverOpen = StartCoroutine(OpenAfterGameOver());
        }

        private void OnOnlineEnded()
        {
            CancelGameOverOpen();
            if (_resultIsIn)
            {
                Head(MenuText.WaitingHeading(_modes.OpenRoomName));
            }
            else
            {
                Head(MenuText.FriendDisconnectedHeading);
                _resultTitle.text = MenuText.WaitingForAPlayer;
                _resultScore.text = _modes.OpenRoomName;
            }

            OfferAfterMatch(MenuText.PlayTheComputer, true);
            _confirm.CloseNow();
            _waitingForNewGame = true;
            Open(MenuScreen.GameOver);
        }

        private void OfferAfterMatch(string playText, bool canChangeDifficulty)
        {
            if (_playAgainLabel != null)
            {
                _playAgainLabel.text = playText;
            }

            _changeDifficulty.gameObject.SetActive(canChangeDifficulty);
        }

        private void Head(string heading)
        {
            if (_resultEyebrow != null)
            {
                _resultEyebrow.text = heading;
            }
        }

        private void WriteMatchResult()
        {
            var won = _modes.LastWinner == _modes.LocalPlayer;
            _resultTitle.text = MatchText.Result(won, _modes.OpponentNickname);
            _resultScore.text = _modes.ScoreOf(_modes.LocalPlayer) + " : " + _modes.ScoreOf(Opposite(_modes.LocalPlayer));
            _resultIsIn = true;
        }

        private IEnumerator OpenAfterGameOver()
        {
            yield return new WaitForSecondsRealtime(_gameOverDelay);
            _gameOverOpen = null;
            Open(MenuScreen.GameOver);
        }

        private static Side Opposite(Side side) => side == Side.Near ? Side.Far : Side.Near;

        private void CancelGameOverOpen()
        {
            if (_gameOverOpen == null)
            {
                return;
            }

            StopCoroutine(_gameOverOpen);
            _gameOverOpen = null;
        }

        private void RestartMatch()
        {
            Close();
            _modes.Restart();
        }

        private void TogglePassthrough()
        {
            _modes.TogglePassthrough();
            RefreshPassthrough();
        }

        private void RefreshPauseHeadings()
        {
            if (_pauseEyebrow != null)
            {
                _pauseEyebrow.text = MenuText.PauseEyebrow(_modes.CanPause);
            }

            if (_pauseHeading != null)
            {
                _pauseHeading.text = MenuText.PauseHeading(_modes.CanPause);
            }
        }

        private void RefreshVoice()
        {
            var voice = _modes.Voice;
            _microphone.gameObject.SetActive(voice != null);
            _friendVoice.gameObject.SetActive(voice != null);
            if (voice == null)
            {
                return;
            }

            _microphoneState.text = MenuText.Microphone(voice);
            _friendVoiceState.text = MenuText.FriendVoice(voice);
        }

        private void RefreshPassthrough()
        {
            _passthroughState.text = "Passthrough: " + (_modes.PassthroughOn ? "ON" : "OFF");
        }

        private void AskToQuit()
        {
            _confirm.Open("Quit this match?", "The current score will be lost.", "Quit match", () => GoToMenu(null));
        }

        private void GoToMenu(MenuScreen? entry)
        {
            var loader = _loader.Value;
            if (loader.IsLoading)
            {
                return;
            }

            _modes.LeaveOnline();
            _modes.SetPaused(false);
            AppServices.MenuEntry = entry;
            loader.Load(SceneNames.Menu);
        }
    }
}
