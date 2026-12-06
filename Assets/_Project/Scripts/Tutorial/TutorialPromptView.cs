using PingPong.Presentation;
using PingPong.Gameplay;
using System;
using System.Collections;
using TMPro;
using UnityEngine;

namespace PingPong.Tutorial
{
    public sealed class TutorialPromptView : MonoBehaviour, ITutorialCues
    {
        [SerializeField] private Transform _visual;
        [SerializeField] private TMP_Text _text;
        [SerializeField] private TMP_Text _stepLabel;
        [SerializeField] private GameObject _ownZone;
        [SerializeField] private GameObject _opponentZone;
        [SerializeField] private PopButton _continueButton;
        [SerializeField] private PopButton _backToMenuButton;
        [SerializeField] private GameObject[] _interactionSurfaces;
        [SerializeField, Min(0f)] private float _continueDelaySeconds = 0.8f;
        [SerializeField] private Material _wrongZoneMaterial;
        [SerializeField, Min(0.1f)] private float _wrongZoneSeconds = 1f;
        [SerializeField, Min(0.5f)] private float _noteSeconds = 4f;
        [SerializeField, Min(0.05f)] private float _popInSeconds = 0.25f;

        private Coroutine _popIn;
        private string _stepText;
        private Coroutine _wrongFlash;
        private Coroutine _continueDelay;
        private bool _shown;
        private float _noteSecondsLeft;
        private bool _suppressed;
        private PopButton _availableButton;
        private bool _ownZoneLit;
        private bool _opponentZoneLit;
        private Material _rightZoneMaterial;

        public event Action ContinuePressed;
        public event Action BackToMenuPressed;

        private void OnValidate()
        {
            Validation.Require(_continueButton, "the continue button", this);
            Validation.Require(_backToMenuButton, "the back to menu button", this);
            Validation.Require(_wrongZoneMaterial, "the wrong zone material", this);
            Validation.Require(_visual, "the visual root", this);
            Validation.Require(_text, "the text", this);
            Validation.Require(_stepLabel, "the step label", this);
            Validation.Require(_ownZone, "the own half zone", this);
            Validation.Require(_opponentZone, "the opponent half zone", this);
        }

        private void OnEnable()
        {
            _continueButton.Activated += RaiseContinuePressed;
            _backToMenuButton.Activated += RaiseBackToMenuPressed;
            _shown = false;
            _suppressed = false;
            ApplyVisibility();
            HideZones();
        }

        private void OnDisable()
        {
            _continueButton.Activated -= RaiseContinuePressed;
            _backToMenuButton.Activated -= RaiseBackToMenuPressed;
        }

        private void RaiseContinuePressed() => ContinuePressed?.Invoke();

        private void RaiseBackToMenuPressed() => BackToMenuPressed?.Invoke();

        public void ShowBackToMenu()
        {
            StopContinueDelay();
            SetAvailableButton(_backToMenuButton);
        }

        public void ShowContinue()
        {
            StopContinueDelay();
            _continueDelay = StartCoroutine(ShowContinueAfterDelay());
        }

        private IEnumerator ShowContinueAfterDelay()
        {
            yield return new WaitForSecondsRealtime(_continueDelaySeconds);
            _continueDelay = null;
            SetAvailableButton(_continueButton);
        }

        private void SetAvailableButton(PopButton button)
        {
            _availableButton = button;
            _continueButton.gameObject.SetActive(button == _continueButton);
            _backToMenuButton.gameObject.SetActive(button == _backToMenuButton);
            ApplyVisibility();
        }

        public void SetSuppressed(bool suppressed)
        {
            _suppressed = suppressed;
            ApplyVisibility();
        }

        private void ApplyVisibility()
        {
            var visible = _shown && !_suppressed;
            var appearing = visible && !_visual.gameObject.activeSelf;
            _visual.gameObject.SetActive(visible);
            if (appearing)
            {
                StartPopIn();
            }

            foreach (var surface in _interactionSurfaces)
            {
                surface.SetActive(_availableButton != null && !_suppressed);
            }
        }

        private void StopContinueDelay()
        {
            if (_continueDelay == null)
            {
                return;
            }

            StopCoroutine(_continueDelay);
            _continueDelay = null;
        }

        public void ShowPrompt(string text, StepPosition position)
        {
            StopContinueDelay();
            SetAvailableButton(null);
            _stepText = text;
            _noteSecondsLeft = 0f;
            _stepLabel.text = position.Label;
            Display(text);
        }

        public void ShowNote(string text)
        {
            _noteSecondsLeft = _noteSeconds;
            Display(text);
        }

        private void Update()
        {
            if (_noteSecondsLeft <= 0f || !_visual.gameObject.activeSelf)
            {
                return;
            }

            _noteSecondsLeft -= Time.unscaledDeltaTime;
            if (_noteSecondsLeft <= 0f && _stepText != null)
            {
                Display(_stepText);
            }
        }

        private void Display(string text)
        {
            StopPopIn();
            _text.text = text;
            _shown = true;
            ApplyVisibility();
            StartPopIn();
        }

        private void StartPopIn()
        {
            StopPopIn();
            _popIn = StartCoroutine(UiTween.Run(_popInSeconds, progress => _visual.localScale = Vector3.one * UiTween.EaseOutBack(progress)));
        }

        public void HidePrompt()
        {
            _stepText = null;
            _noteSecondsLeft = 0f;
            StopContinueDelay();
            SetAvailableButton(null);
            StopPopIn();
            _shown = false;
            ApplyVisibility();
        }

        public void ShowZones(TableZones zones)
        {
            _opponentZoneLit = true;
            _ownZoneLit = zones == TableZones.BothHalves;
            ApplyZoneLighting();
        }

        public void HideZones()
        {
            _opponentZoneLit = false;
            _ownZoneLit = false;
            ApplyZoneLighting();
        }

        public void FlagWrong(TableHalf half)
        {
            ApplyZoneLighting();
            _wrongFlash = StartCoroutine(FlashWrong(half == TableHalf.Own ? _ownZone : _opponentZone));
        }

        private IEnumerator FlashWrong(GameObject zone)
        {
            zone.GetComponent<Renderer>().sharedMaterial = _wrongZoneMaterial;
            zone.SetActive(true);
            yield return new WaitForSeconds(_wrongZoneSeconds);
            _wrongFlash = null;
            ApplyZoneLighting();
        }

        private void ApplyZoneLighting()
        {
            if (_wrongFlash != null)
            {
                StopCoroutine(_wrongFlash);
                _wrongFlash = null;
            }

            if (_rightZoneMaterial == null)
            {
                _rightZoneMaterial = _opponentZone.GetComponent<Renderer>().sharedMaterial;
            }

            _ownZone.GetComponent<Renderer>().sharedMaterial = _rightZoneMaterial;
            _opponentZone.GetComponent<Renderer>().sharedMaterial = _rightZoneMaterial;
            _ownZone.SetActive(_ownZoneLit);
            _opponentZone.SetActive(_opponentZoneLit);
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
