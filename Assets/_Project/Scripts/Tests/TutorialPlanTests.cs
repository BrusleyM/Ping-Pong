using System.Collections.Generic;
using Framework.Sequencing;
using NUnit.Framework;
using PingPong.Tutorial;

namespace PingPong.Tests
{
    public class TutorialPlanTests
    {
        private float Minimum => _scenario.Timing.LessonMinimumSecondsWhenAlreadyDone;

        private TutorialScenario _scenario;
        private SequenceRunner _tutorial;

        [SetUp]
        public void SetUp()
        {
            _scenario = new TutorialScenario();
            _tutorial = _scenario.BuildRunner();
        }

        private string LastPrompt => _scenario.Cues.Journal.FindLast(entry => entry != "continue" && entry != "back to menu" && !entry.StartsWith("zones"));

        private void PlayThroughIntroAndPaddle()
        {
            _scenario.Continued.Raise();
            _scenario.Continued.Raise();
            _scenario.PaddleHeld.Raise();
        }

        private void PlayThroughRules()
        {
            _scenario.ServeLanded.Raise();
            _scenario.ReturnLanded.Raise();
        }

        [Test]
        public void The_tutorial_has_an_intro_a_controllers_a_rules_a_play_and_a_finish_stage_in_that_order()
        {
            var stageNames = new List<string>();
            _tutorial.StepEntered += (step, index) => stageNames.Add(step.Name);

            _tutorial.Start();
            _tutorial.SkipCurrentStep();
            _tutorial.SkipCurrentStep();
            _tutorial.SkipCurrentStep();
            _tutorial.SkipCurrentStep();

            Assert.AreEqual(new[] { TutorialPlan.IntroStage, TutorialPlan.ControllersStage, TutorialPlan.RulesStage, TutorialPlan.PlayStage, TutorialPlan.FinishStage }, stageNames);
        }

        [Test]
        public void The_intro_shows_the_welcome_and_the_overview_each_with_a_continue_button()
        {
            _tutorial.Start();
            _scenario.Continued.Raise();
            _scenario.Continued.Raise();

            Assert.AreEqual(
                new[] { $"show {TutorialText.Welcome}", "continue", "hide", $"show {TutorialText.Overview}", "continue", "hide", $"show {TutorialText.GrabPaddle}" },
                _scenario.Cues.Journal);
        }

        [Test]
        public void Picking_up_the_paddle_starts_the_rules_with_the_serve_lesson_on_the_lit_zones()
        {
            _tutorial.Start();

            PlayThroughIntroAndPaddle();

            Assert.AreEqual(TutorialPlan.RulesStage, _tutorial.CurrentStep.Name);
            var journal = _scenario.Cues.Journal;
            Assert.AreEqual(new[] { $"show {TutorialText.ServeLesson}", $"zones on {TableZones.BothHalves}" }, journal.GetRange(journal.Count - 2, 2));
        }

        [Test]
        public void A_paddle_already_held_when_the_controllers_stage_starts_skips_straight_to_the_serve_lesson()
        {
            _scenario.PaddleHeld.AlreadySatisfied = true;
            var tutorial = _scenario.BuildRunner();
            tutorial.Start();
            _scenario.Continued.Raise();
            _scenario.Continued.Raise();

            Assert.AreEqual($"show {TutorialText.ServeLesson}", LastPrompt);
            Assert.AreEqual(0, _scenario.PaddleHeld.ListenerCount);
        }

        [Test]
        public void The_serve_lesson_explains_and_practises_the_serve_in_one_step_then_the_return_lesson_does_the_same_then_the_practice_game_follows()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();

            _scenario.ServeLanded.Raise();
            Assert.AreEqual($"zones on {TableZones.OpponentHalf}", _scenario.Cues.Journal[_scenario.Cues.Journal.Count - 1]);
            CollectionAssert.Contains(_scenario.Cues.Journal, $"show {TutorialText.ReturnLesson}");

            _scenario.ReturnLanded.Raise();
            Assert.AreEqual($"show {TutorialText.Practice(_scenario.PracticePoints)}", LastPrompt);
        }

        [Test]
        public void The_rules_never_explain_the_serve_or_the_return_a_second_time_in_a_card()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            PlayThroughRules();

            var shown = _scenario.Cues.Journal.FindAll(entry => entry.StartsWith("show "));
            Assert.AreEqual(1, shown.FindAll(entry => entry == $"show {TutorialText.ServeLesson}").Count);
            Assert.AreEqual(1, shown.FindAll(entry => entry == $"show {TutorialText.ReturnLesson}").Count);
        }

        [Test]
        public void A_serve_made_before_the_serve_lesson_completes_only_the_serve_lesson_after_the_minimum_time()
        {
            _scenario.ServeLanded.AlreadySatisfied = true;
            _tutorial.Start();

            PlayThroughIntroAndPaddle();
            _tutorial.Advance(Minimum + 0.1f);

            Assert.AreEqual($"show {TutorialText.ReturnLesson}", LastPrompt);
        }

        [Test]
        public void A_serve_and_a_return_made_during_the_intro_each_keep_their_lesson_up_for_the_minimum_time_and_then_complete_it()
        {
            _scenario.ServeLanded.AlreadySatisfied = true;
            _scenario.ReturnLanded.AlreadySatisfied = true;
            _tutorial.Start();

            PlayThroughIntroAndPaddle();
            Assert.AreEqual($"show {TutorialText.ServeLesson}", LastPrompt);

            _tutorial.Advance(Minimum - 0.1f);
            Assert.AreEqual($"show {TutorialText.ServeLesson}", LastPrompt);

            _tutorial.Advance(0.2f);
            Assert.AreEqual($"show {TutorialText.ReturnLesson}", LastPrompt);

            _tutorial.Advance(Minimum + 0.1f);
            Assert.AreEqual($"show {TutorialText.Practice(_scenario.PracticePoints)}", LastPrompt);
        }

        [Test]
        public void Playing_the_shot_again_while_the_lesson_is_held_does_not_end_it_early()
        {
            _scenario.ServeLanded.AlreadySatisfied = true;
            _tutorial.Start();
            PlayThroughIntroAndPaddle();

            _scenario.ServeLanded.Raise();
            _tutorial.Advance(Minimum - 0.1f);

            Assert.AreEqual($"show {TutorialText.ServeLesson}", LastPrompt);
        }

        [Test]
        public void A_lesson_whose_shot_is_made_while_it_is_up_completes_at_once_with_no_minimum_time()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();

            _scenario.ServeLanded.Raise();

            Assert.AreEqual($"show {TutorialText.ReturnLesson}", LastPrompt);
        }

        [Test]
        public void After_the_rules_the_play_stage_starts_the_practice_game()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();

            PlayThroughRules();

            Assert.AreEqual(TutorialPlan.PlayStage, _tutorial.CurrentStep.Name);
            Assert.AreEqual($"show {TutorialText.Practice(_scenario.PracticePoints)}", LastPrompt);
        }

        [Test]
        public void Finishing_the_practice_game_shows_the_scoring_rule_card_and_then_the_congratulations_with_a_back_to_menu_button()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            PlayThroughRules();

            _scenario.PracticeFinished.Raise();
            Assert.AreEqual(TutorialPlan.FinishStage, _tutorial.CurrentStep.Name);
            Assert.AreEqual($"show {TutorialText.ScoringRule}", LastPrompt);

            _scenario.Continued.Raise();
            Assert.AreEqual(new[] { $"show {TutorialText.Finished}", "back to menu" }, _scenario.Cues.Journal.GetRange(_scenario.Cues.Journal.Count - 2, 2));
        }

        [Test]
        public void The_congratulations_never_ends_by_itself_and_ends_the_tutorial_only_when_back_to_menu_is_pressed()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            PlayThroughRules();
            _scenario.PracticeFinished.Raise();
            _scenario.Continued.Raise();

            _tutorial.Advance(600f);
            Assert.AreEqual(SequenceState.Running, _tutorial.State);

            _scenario.BackToMenu.Raise();
            Assert.AreEqual(SequenceState.Completed, _tutorial.State);
        }

        [Test]
        public void Pressing_back_to_menu_before_the_congratulations_does_nothing()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            PlayThroughRules();

            _scenario.BackToMenu.Raise();

            Assert.AreEqual(SequenceState.Running, _tutorial.State);
            Assert.AreEqual(TutorialPlan.PlayStage, _tutorial.CurrentStep.Name);
        }

        [Test]
        public void The_serve_lesson_lights_both_halves_and_the_return_lesson_lights_only_the_opponents_half()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            var journal = _scenario.Cues.Journal;
            Assert.AreEqual(new[] { $"show {TutorialText.ServeLesson}", $"zones on {TableZones.BothHalves}" }, journal.GetRange(journal.Count - 2, 2));

            _scenario.ServeLanded.Raise();
            Assert.AreEqual(new[] { $"show {TutorialText.ReturnLesson}", $"zones on {TableZones.OpponentHalf}" }, journal.GetRange(journal.Count - 2, 2));

            _scenario.ReturnLanded.Raise();
            Assert.Greater(journal.LastIndexOf("zones off"), journal.LastIndexOf($"zones on {TableZones.OpponentHalf}"));
            Assert.Less(journal.LastIndexOf("zones off"), journal.LastIndexOf($"show {TutorialText.Practice(_scenario.PracticePoints)}"));
        }

        [Test]
        public void Cancelling_during_the_return_lesson_turns_the_zones_off()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            _scenario.ServeLanded.Raise();

            _tutorial.Cancel();

            CollectionAssert.Contains(_scenario.Cues.Journal, "zones off");
        }

        [Test]
        public void Skipping_a_stage_hides_its_prompt_and_stops_listening_for_its_signal()
        {
            _tutorial.Start();
            _scenario.Continued.Raise();
            _scenario.Continued.Raise();
            Assert.AreEqual(1, _scenario.PaddleHeld.ListenerCount);

            _tutorial.SkipCurrentStep();

            Assert.AreEqual(0, _scenario.PaddleHeld.ListenerCount);
            Assert.AreEqual(TutorialPlan.RulesStage, _tutorial.CurrentStep.Name);
        }

        [Test]
        public void Every_prompt_is_numbered_in_order_out_of_the_eight_steps_of_the_tutorial()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            PlayThroughRules();
            _scenario.PracticeFinished.Raise();
            _scenario.Continued.Raise();

            var numbers = _scenario.Cues.Positions.ConvertAll(position => position.Number);
            Assert.AreEqual(new[] { 1, 2, 3, 4, 5, 6, 7, 8 }, numbers);
            Assert.That(_scenario.Cues.Positions, Has.All.Matches<StepPosition>(position => position.Total == 8));
        }

        [Test]
        public void A_step_position_reads_as_step_n_of_m()
        {
            Assert.AreEqual("Step 3 of 10", new StepPosition(3, 10).Label);
        }

        [Test]
        public void Cancelling_the_tutorial_hides_the_prompt_and_releases_every_signal()
        {
            _tutorial.Start();
            _scenario.Continued.Raise();
            _scenario.Continued.Raise();

            _tutorial.Cancel();

            Assert.AreEqual("hide", LastPrompt);
            Assert.AreEqual(0, _scenario.PaddleHeld.ListenerCount);
        }

        [Test]
        public void A_signal_raised_before_its_step_is_ignored()
        {
            _tutorial.Start();

            _scenario.ServeLanded.Raise();
            _scenario.PracticeFinished.Raise();

            Assert.AreEqual(TutorialPlan.IntroStage, _tutorial.CurrentStep.Name);
        }

        [Test]
        public void The_intro_and_the_rule_cards_never_move_on_by_themselves()
        {
            _tutorial.Start();
            _tutorial.Advance(60f);
            Assert.AreEqual($"show {TutorialText.Welcome}", _scenario.Cues.Journal[0]);
            Assert.AreEqual(1, _scenario.Cues.Positions.Count);

            PlayThroughIntroAndPaddle();
            PlayThroughRules();
            _scenario.PracticeFinished.Raise();
            _tutorial.Advance(60f);
            Assert.AreEqual("continue", _scenario.Cues.Journal[_scenario.Cues.Journal.Count - 1]);
        }

        [Test]
        public void A_wrong_landing_reported_by_a_lesson_condition_flags_that_half_of_the_table()
        {
            var misses = new MissingCondition();
            var cues = new RecordingCues();
            var step = PromptStep.UntilSatisfiedOnZones("lesson", cues, new StepNumbering(), misses, TableZones.BothHalves, 0f);
            var runner = Framework.Sequencing.Sequence.Named("t").Stage("s", stage => stage.Then(step)).Build();
            runner.Start();

            misses.Miss(TableHalf.Opponent);

            CollectionAssert.Contains(cues.Journal, "wrong Opponent");
            runner.Cancel();
            misses.Miss(TableHalf.Own);
            CollectionAssert.DoesNotContain(cues.Journal, "wrong Own");
        }

        private sealed class MissingCondition : Framework.Sequencing.IStepCondition, IShotMisses
        {
            public event System.Action Satisfied;
            public event System.Action<TableHalf> Missed;

            public void Arm()
            {
            }

            public void Disarm()
            {
            }

            public void Miss(TableHalf half) => Missed?.Invoke(half);
        }
    }
}
