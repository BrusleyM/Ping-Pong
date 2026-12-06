using PingPong.Presentation;
using PingPong.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace PingPong.Tutorial
{
    public sealed class TutorialPromptView : MonoBehaviour, ITutorialCues
    {
        [SerializeField] private Transform _visual;
        [SerializeField] private UiTheme _theme;
        [SerializeField] private Image _fill;
        [SerializeField] private Image _border;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private TMP_Text _stepLabel;
        [SerializeField] private GameObject _ownZone;
        [SerializeField] private GameObject _opponentZone;
        [SerializeField, Min(0.05f)] private float _popInSeconds = 0.25f;

        private Coroutine _popIn;
        private string _stepText;

        private void OnValidate()
        {
            Validation.Require(_visual, "the visual root", this);
            Validation.Require(_theme, "the UI theme", this);
            Validation.Require(_fill, "the fill", this);
            Validation.Require(_border, "the border", this);
            Validation.Require(_text, "the text", this);
            Validation.Require(_stepLabel, "the step label", this);
            Validation.Require(_ownZone, "the own half zone", this);
            Validation.Require(_opponentZone, "the opponent half zone", this);
        }

        private void OnEnable()
        {
            BannerLooks.Neutral(_theme).Apply(_fill, _border, _text, _stepLabel);
            _visual.gameObject.SetActive(false);
            HideZones();
        }

        public void ShowPrompt(string text, StepPosition position)
        {
            _stepText = text;
            _stepLabel.text = position.Label;
            Display(text);
        }

        public void ShowNote(string text)
        {
            Display(text);
        }

        public void ShowStepPromptAgain()
        {
            if (_stepText != null)
            {
                Display(_stepText);
            }
        }

        private void Display(string text)
        {
            StopPopIn();
            _text.text = text;
            _visual.gameObject.SetActive(true);
            _popIn = StartCoroutine(UiTween.Run(_popInSeconds, progress => _visual.localScale = Vector3.one * UiTween.EaseOutBack(progress)));
        }

        public void HidePrompt()
        {
            _stepText = null;
            StopPopIn();
            _visual.gameObject.SetActive(false);
        }

        public void ShowZones(TableZones zones)
        {
            _opponentZone.SetActive(true);
            _ownZone.SetActive(zones == TableZones.BothHalves);
        }

        public void HideZones()
        {
            _opponentZone.SetActive(false);
            _ownZone.SetActive(false);
        }

        private void StopPopIn()
        {
            if (_popIn == null)
            {
                return;
            }

            StopCoroutine(_popIn);
            _popIn = null;
        }
    }
}
