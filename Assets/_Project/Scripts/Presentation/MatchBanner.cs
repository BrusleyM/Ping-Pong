using System.Collections;
using PingPong.Core;
using PingPong.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PingPong.Presentation
{
    public sealed class MatchBanner : MonoBehaviour
    {
        [SerializeField] MatchController _match;
        [SerializeField] GameModeController _modes;
        [SerializeField] UiTheme _theme;
        [SerializeField] Transform _visual;
        [SerializeField] Image _fill;
        [SerializeField] Image _border;
        [SerializeField] Image _icon;
        [SerializeField] TMP_Text _title;
        [SerializeField] TMP_Text _reason;
        [SerializeField] GameObject _confetti;
        [Tooltip("One icon per banner kind, in BannerKind order: point won, point lost, let, game won, game lost, your serve.")]
        [SerializeField] Sprite[] _icons;
        [SerializeField, Min(1f)] float _titleSize = 96f;
        [SerializeField, Min(1f)] float _reasonSize = 48f;
        [SerializeField, Min(100f)] float _maxTextWidth = 1100f;
        [SerializeField, Range(0.1f, 1f)] float _popFrom = 0.6f;
        [SerializeField, Min(0.05f)] float _popIn = 0.28f;
        [SerializeField, Min(0.05f)] float _popOut = 0.2f;
        [SerializeField, Min(0.1f)] float _hold = 1.4f;
        [Tooltip("How long the serve cue stays, short so it clears the view before the swing.")]
        [SerializeField, Min(0.1f)] float _serveHold = 0.7f;

        Coroutine _running;
        bool _showing;
        bool _serveQueued;

        public event System.Action ShowingChanged;

        public bool IsShowing => _showing;

        Side Local => _modes != null ? _modes.LocalPlayer : Side.Near;

        GameMode Mode => _modes != null ? _modes.Mode : GameMode.Online;

        string OpponentName => MatchText.OpponentName(Mode, HudNames.OpponentLabel(_theme, _modes), Friend);

        string Friend => _modes != null ? _modes.OpponentNickname : null;

        void OnValidate()
        {
            Validation.Require(_match, "the Match Controller", this);
            Validation.Require(_theme, "the UI theme", this);
            Validation.Require(_visual, "the visual root", this);
            Validation.Require(_fill, "the fill", this);
            Validation.Require(_border, "the border", this);
            Validation.Require(_icon, "the icon", this);
            Validation.Require(_title, "the title", this);
            Validation.Require(_reason, "the reason", this);
            Validation.Require(_confetti, "the confetti", this);
        }

        void OnEnable()
        {
            _match.PointWon += OnPointWon;
            _match.GameWon += OnGameWon;
            _match.Let += OnLet;
            _match.ServeOpened += OnServeOpened;
            if (_modes != null)
            {
                _modes.MatchStarted += Hide;
                _modes.MenuOpenChanged += OnMenuOpenChanged;
            }

            Conceal();
        }

        void OnDisable()
        {
            _match.PointWon -= OnPointWon;
            _match.GameWon -= OnGameWon;
            _match.Let -= OnLet;
            _match.ServeOpened -= OnServeOpened;
            if (_modes != null)
            {
                _modes.MatchStarted -= Hide;
                _modes.MenuOpenChanged -= OnMenuOpenChanged;
            }

            Hide();
        }

        void OnMenuOpenChanged(bool open)
        {
            if (open) Hide();
        }

        void OnPointWon(Side winner, PointReason reason)
        {
            if (_match.Phase == MatchPhase.GameOver) return;
            Show(BannerKinds.ForPoint(winner, Local), MatchText.PointTitle(winner, Local, Mode, Friend), MatchText.Describe(reason));
        }

        void OnGameWon(Side winner) => Show(BannerKinds.ForGame(winner, Local), MatchText.Game(winner, Local, OpponentName), string.Empty);

        void OnLet() => Show(BannerKind.Let, MatchText.Let, string.Empty);

        void OnServeOpened(Side server)
        {
            if (server != Local) return;
            if (_running != null) _serveQueued = true;
            else ShowServeCue();
        }

        void ShowServeCue() => Show(BannerKind.YourServe, MatchText.YourServe, string.Empty);

        void Hide()
        {
            Stop();
            Conceal();
        }

        void Show(BannerKind kind, string title, string reason)
        {
            if (_modes != null && _modes.IsMenuOpen) return;
            Stop();
            Dress(kind, title, reason);
            Reveal();
            float hold = kind == BannerKind.YourServe ? _serveHold : _hold;
            _running = StartCoroutine(Animate(BannerKinds.StaysOnScreen(kind), hold));
        }

        void Dress(BannerKind kind, string title, string reason)
        {
            BannerLooks.For(_theme, kind).Apply(_fill, _border, _title, _reason);
            Fit(_title, title, _titleSize);
            Fit(_reason, reason, _reasonSize);
            _reason.gameObject.SetActive(reason.Length > 0);
            _icon.sprite = (int)kind < _icons.Length ? _icons[(int)kind] : null;
            _icon.enabled = _icon.sprite != null;
            _confetti.SetActive(kind == BannerKind.GameWon);
        }

        void Fit(TMP_Text text, string value, float baseSize)
        {
            text.fontSize = baseSize;
            text.text = value;
            text.fontSize = TextFit.Size(baseSize, text.GetPreferredValues(value).x, _maxTextWidth);
        }

        void Reveal() => SetShowing(true);

        void Conceal() => SetShowing(false);

        void SetShowing(bool showing)
        {
            _visual.gameObject.SetActive(showing);
            if (_showing == showing) return;
            _showing = showing;
            ShowingChanged?.Invoke();
        }

        void Stop()
        {
            _serveQueued = false;
            if (_running == null) return;
            StopCoroutine(_running);
            _running = null;
        }

        IEnumerator Animate(bool stay, float hold)
        {
            yield return UiTween.Run(_popIn, t => _visual.localScale = Vector3.one * Mathf.LerpUnclamped(_popFrom, 1f, UiTween.EaseOutBack(t)));
            if (stay) { _running = null; yield break; }
            yield return new WaitForSecondsRealtime(hold);
            yield return UiTween.Run(_popOut, t => _visual.localScale = Vector3.one * (1f - UiTween.EaseInCubic(t)));
            Conceal();
            _running = null;
            if (!_serveQueued) yield break;
            _serveQueued = false;
            if (_match.IsServeOpen) ShowServeCue();
        }
    }
}
