using System.Collections.Generic;
using Framework.Sequencing;
using NUnit.Framework;
using PingPong.Tutorial;

namespace PingPong.Tests
{
    public class TutorialPlanTests
    {
        private TutorialScenario _scenario;
        private SequenceRunner _tutorial;

        [SetUp]
        public void SetUp()
        {
            _scenario = new TutorialScenario();
            _tutorial = _scenario.BuildRunner();
        }

        private string LastPrompt => _scenario.Cues.Journal[_scenario.Cues.Journal.Count - 1];

        private void PlayThroughIntroAndPaddle()
        {
            _tutorial.Advance(1f);
            _tutorial.Advance(2f);
            _scenario.PaddleHeld.Raise();
        }

        private void PlayThroughRules()
        {
            _tutorial.Advance(4f);
            _tutorial.Advance(4f);
            _tutorial.Advance(4f);
        }

        [Test]
        public void The_tutorial_has_an_intro_a_controllers_a_rules_and_a_play_stage_in_that_order()
        {
            var stageNames = new List<string>();
            _tutorial.StepEntered += (step, index) => stageNames.Add(step.Name);

            _tutorial.Start();
            _tutorial.SkipCurrentStep();
            _tutorial.SkipCurrentStep();
            _tutorial.SkipCurrentStep();

            Assert.AreEqual(new[] { TutorialPlan.IntroStage, TutorialPlan.ControllersStage, TutorialPlan.RulesStage, TutorialPlan.PlayStage }, stageNames);
        }

        [Test]
        public void The_intro_shows_the_welcome_and_the_overview_for_their_durations()
        {
            _tutorial.Start();
            _tutorial.Advance(1f);
            _tutorial.Advance(2f);

            Assert.AreEqual(
                new[] { $"show {TutorialText.Welcome}", "hide", $"show {TutorialText.Overview}", "hide", $"show {TutorialText.GrabPaddle}" },
                _scenario.Cues.Journal);
        }

        [Test]
        public void Picking_up_the_paddle_starts_the_rules_with_the_serve_rule()
        {
            _tutorial.Start();

            PlayThroughIntroAndPaddle();

            Assert.AreEqual(TutorialPlan.RulesStage, _tutorial.CurrentStep.Name);
            Assert.AreEqual($"show {TutorialText.ServeRule}", LastPrompt);
        }

        [Test]
        public void A_paddle_already_held_when_the_controllers_stage_starts_skips_straight_to_the_serve_rule()
        {
            _scenario.PaddleHeld.AlreadySatisfied = true;
            var tutorial = _scenario.BuildRunner();
            tutorial.Start();
            tutorial.Advance(1f);
            tutorial.Advance(2f);

            Assert.AreEqual($"show {TutorialText.ServeRule}", LastPrompt);
            Assert.AreEqual(0, _scenario.PaddleHeld.ListenerCount);
        }

        [Test]
        public void The_rule_cards_follow_each_other_serve_then_return_then_scoring_each_for_the_rule_duration()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();

            _tutorial.Advance(4f);
            Assert.AreEqual($"show {TutorialText.ReturnRule}", LastPrompt);

            _tutorial.Advance(4f);
            Assert.AreEqual($"show {TutorialText.ScoringRule}", LastPrompt);
        }

        [Test]
        public void After_the_rules_the_play_stage_asks_the_player_to_serve_onto_the_lit_zones()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();

            PlayThroughRules();

            Assert.AreEqual(TutorialPlan.PlayStage, _tutorial.CurrentStep.Name);
            CollectionAssert.Contains(_scenario.Cues.Journal, $"show {TutorialText.ServeLesson}");
        }

        [Test]
        public void Serving_and_returning_lead_to_the_practice_game_and_finishing_it_leads_to_the_closing_message_and_completion()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            PlayThroughRules();

            _scenario.ServeLanded.Raise();
            _scenario.ReturnLanded.Raise();
            Assert.AreEqual($"show {TutorialText.Practice(_scenario.PracticePoints)}", LastPrompt);

            _scenario.PracticeFinished.Raise();
            Assert.AreEqual($"show {TutorialText.Finished}", LastPrompt);

            _tutorial.Advance(3f);
            Assert.AreEqual(SequenceState.Completed, _tutorial.State);
        }

        [Test]
        public void The_serve_lesson_lights_both_halves_and_the_return_lesson_lights_only_the_opponents_half()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            PlayThroughRules();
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
            PlayThroughRules();
            _scenario.ServeLanded.Raise();

            _tutorial.Cancel();

            CollectionAssert.Contains(_scenario.Cues.Journal, "zones off");
        }

        [Test]
        public void Skipping_a_stage_hides_its_prompt_and_stops_listening_for_its_signal()
        {
            _tutorial.Start();
            _tutorial.Advance(1f);
            _tutorial.Advance(2f);
            Assert.AreEqual(1, _scenario.PaddleHeld.ListenerCount);

            _tutorial.SkipCurrentStep();

            Assert.AreEqual(0, _scenario.PaddleHeld.ListenerCount);
            Assert.AreEqual(TutorialPlan.RulesStage, _tutorial.CurrentStep.Name);
        }

        [Test]
        public void Every_prompt_is_numbered_in_order_out_of_the_ten_steps_of_the_tutorial()
        {
            _tutorial.Start();
            PlayThroughIntroAndPaddle();
            PlayThroughRules();
            _scenario.ServeLanded.Raise();
            _scenario.ReturnLanded.Raise();
            _scenario.PracticeFinished.Raise();

            var numbers = _scenario.Cues.Positions.ConvertAll(position => position.Number);
            Assert.AreEqual(new[] { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10 }, numbers);
            Assert.That(_scenario.Cues.Positions, Has.All.Matches<StepPosition>(position => position.Total == 10));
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
            _tutorial.Advance(1f);
            _tutorial.Advance(2f);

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
        public void The_default_timing_profile_gives_the_welcome_2_5_seconds_the_overview_and_closing_3_seconds_and_each_rule_4_seconds()
        {
            var profile = UnityEngine.ScriptableObject.CreateInstance<TutorialProfile>();

            Assert.AreEqual(2.5f, profile.Timing.WelcomeSeconds);
            Assert.AreEqual(3f, profile.Timing.OverviewSeconds);
            Assert.AreEqual(4f, profile.Timing.RuleSeconds);
            Assert.AreEqual(3f, profile.Timing.FinishedSeconds);
            UnityEngine.Object.DestroyImmediate(profile);
        }
    }
}
