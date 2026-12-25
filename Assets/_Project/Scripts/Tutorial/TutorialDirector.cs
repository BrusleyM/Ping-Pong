using Framework.Sequencing;
using PingPong.Core;
using PingPong.Gameplay;
using PingPong.Presentation;
using UnityEngine;

namespace PingPong.Tutorial
{
    [RequireComponent(typeof(SequentialTask))]
    public sealed class TutorialDirector : MonoBehaviour
    {
        [SerializeField] private GameModeController _modes;
        [SerializeField] private MatchController _match;
        [SerializeField] private PaddleGrip _paddle;
        [SerializeField] private Seam<ISceneLoader> _loader;
        [SerializeField] private MatchBanner _banner;
        [SerializeField] private TutorialPromptView _prompt;
        [SerializeField] private TutorialProfile _profile;

        private SequentialTask _task;
        private SequenceRunner _tutorial;
        private TutorialSignals _signals;

        private void OnValidate()
        {
            Validation.Require(_modes, "the Game Mode Controller", this);
            Validation.Require(_match, "the Match Controller", this);
            Validation.Require(_paddle, "the paddle grip", this);
            Validation.Require(_banner, "the match banner", this);
            Validation.Require(_prompt, "the prompt view", this);
            Validation.Require(_profile, "the tutorial profile", this);
            Validation.Seam(_loader, nameof(_loader), this);
        }

        private void Awake()
        {
            _task = GetComponent<SequentialTask>();
            _signals = TutorialSignalFactory.Create(_paddle, _match, ButtonFeed.ForContinue(_prompt), ButtonFeed.ForBackToMenu(_prompt), _modes.LocalPlayer, _profile.PracticePoints);
            _tutorial = TutorialPlan.Build(_signals, _prompt, _profile.Timing, _profile.PracticePoints);
        }

        private void OnEnable()
        {
            if (AppServices.PendingTutorial)
            {
                _signals.Observe();
            }

            _tutorial.StepEntered += PauseWhenFinishing;
            _tutorial.Completed += ReturnToMenu;
            _match.PointWon += ExplainPoint;
            _match.Changed += UpdatePromptSuppression;
            _banner.ShowingChanged += UpdatePromptSuppression;
        }

        private void OnDisable()
        {
            _tutorial.StepEntered -= PauseWhenFinishing;
            _tutorial.Completed -= ReturnToMenu;
            _match.PointWon -= ExplainPoint;
            _match.Changed -= UpdatePromptSuppression;
            _banner.ShowingChanged -= UpdatePromptSuppression;
            _signals.StopObserving();
        }

        private void Start()
        {
            if (AppServices.PendingTutorial)
            {
                _task.Play(_tutorial);
                UpdatePromptSuppression();
            }
        }

        private void UpdatePromptSuppression()
        {
            if (_tutorial.State != SequenceState.Running)
            {
                return;
            }

            _prompt.SetSuppressed(PromptVisibility.IsSuppressed(_match.Phase, _banner.IsShowing));
        }

        private void ExplainPoint(Side winner, PointReason reason)
        {
            if (_tutorial.State == SequenceState.Running)
            {
                _prompt.ShowNote(PointLesson.Explain(_modes.LocalPlayer, winner, reason));
            }
        }

        private void PauseWhenFinishing(ISequenceStep step, int index)
        {
            if (step.Name != TutorialPlan.FinishStage)
            {
                return;
            }

            _modes.SetMenuOpen(true);
            _modes.SetPaused(true);
        }

        private void ReturnToMenu()
        {
            var loader = _loader.Value;
            if (loader.IsLoading)
            {
                return;
            }

            _modes.SetPaused(false);
            _modes.SetMenuOpen(false);
            _match.StopMatch();
            AppServices.PendingTutorial = false;
            loader.Load(SceneNames.Menu);
        }
    }
}
