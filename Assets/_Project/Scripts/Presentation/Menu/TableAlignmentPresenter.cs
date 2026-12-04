using System.Collections;
using Framework;
using PingPong.Gameplay;
using TMPro;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class TableAlignmentPresenter : MonoBehaviour
    {
        [SerializeField] private TableAligner _aligner;
        [SerializeField] private GameModeController _modes;
        [SerializeField] private PauseMenuPresenter _menu;
        [SerializeField] private PopButton _align;
        [SerializeField] private TMP_Text _prompt;
        [SerializeField] private EyeHeightPlacer _promptPlacer;
        [SerializeField, Min(0f)] private float _confirmationSeconds = 2.5f;

        private Coroutine _hiding;

        private void OnValidate()
        {
            Validation.Require(_aligner, "the table aligner", this);
            Validation.Require(_modes, "the Game Mode Controller", this);
            Validation.Require(_menu, "the pause menu", this);
            Validation.Require(_align, "the align button", this);
            Validation.Require(_prompt, "the alignment prompt", this);
            Validation.Require(_promptPlacer, "the prompt placer", this);
        }

        private void Awake()
        {
            _prompt.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            _align.Activated += StartAligning;
            _aligner.StepChanged += Show;
            _modes.MenuRequested += _aligner.Cancel;
            _modes.GameEnded += _aligner.Cancel;
            _modes.OnlineEnded += _aligner.Cancel;
        }

        private void OnDisable()
        {
            _align.Activated -= StartAligning;
            _aligner.StepChanged -= Show;
            _modes.MenuRequested -= _aligner.Cancel;
            _modes.GameEnded -= _aligner.Cancel;
            _modes.OnlineEnded -= _aligner.Cancel;
        }

        private void StartAligning()
        {
            _menu.Close();
            if (!_modes.PassthroughOn)
            {
                _modes.TogglePassthrough();
            }

            _aligner.Begin();
        }

        private void Show()
        {
            if (_hiding != null)
            {
                StopCoroutine(_hiding);
                _hiding = null;
            }

            var text = TableAlignmentText.For(_aligner.Step);
            _prompt.text = text;
            _prompt.gameObject.SetActive(text.Length > 0);
            if (text.Length > 0)
            {
                _promptPlacer.Place();
            }

            if (_aligner.Step == TableAlignmentStep.Aligned)
            {
                _modes.SetPaused(false);
                _hiding = StartCoroutine(HideAfterAWhile());
            }
        }

        private IEnumerator HideAfterAWhile()
        {
            yield return new WaitForSecondsRealtime(_confirmationSeconds);
            _hiding = null;
            _prompt.gameObject.SetActive(false);
        }
    }

    public static class TableAlignmentText
    {
        public static string For(TableAlignmentStep step)
        {
            switch (step)
            {
                case TableAlignmentStep.MarkOwnEnd:
                    return "Hold a controller on the middle of YOUR end\nof the real table and pull the trigger";
                case TableAlignmentStep.MarkOtherEnd:
                    return "Now the middle of the OTHER end\nand pull the trigger";
                case TableAlignmentStep.WrongLength:
                    return "That is not the length of a table\nStart again at YOUR end";
                case TableAlignmentStep.Aligned:
                    return "Table aligned";
                default:
                    return string.Empty;
            }
        }
    }
}
