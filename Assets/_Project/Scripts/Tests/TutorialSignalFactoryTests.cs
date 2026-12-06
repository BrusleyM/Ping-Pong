using System;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Gameplay;
using PingPong.Tutorial;

namespace PingPong.Tests
{
    public class TutorialSignalFactoryTests
    {
        private sealed class FakeMatch
        {
            public event Action<Side> PaddleHit;
            public event Action<Side> TableBounce;
            public event Action<Side, PointReason> PointWon;
            public event Action Let;

            public int PaddleHitListenerCount => PaddleHit?.GetInvocationList().Length ?? 0;
            public int LetListenerCount => Let?.GetInvocationList().Length ?? 0;
            public int PointWonListenerCount => PointWon?.GetInvocationList().Length ?? 0;

            public void Hit(Side side) => PaddleHit?.Invoke(side);
            public void CallLet() => Let?.Invoke();
            public void Bounce(Side side) => TableBounce?.Invoke(side);
            public int TableBounceListenerCount => TableBounce?.GetInvocationList().Length ?? 0;
            public void WinPoint(Side side, PointReason reason = default) => PointWon?.Invoke(side, reason);

            public MatchFeed Feed => new MatchFeed(
                handler => PaddleHit += handler,
                handler => PaddleHit -= handler,
                handler => TableBounce += handler,
                handler => TableBounce -= handler,
                handler => PointWon += handler,
                handler => PointWon -= handler,
                handler => Let += handler,
                handler => Let -= handler,
                () => Phase);

            public MatchPhase Phase = MatchPhase.Rally;

            public void Serve(Side side)
            {
                Phase = MatchPhase.WaitingForServe;
                Hit(side);
                Phase = MatchPhase.Rally;
            }
        }

        private sealed class FakePaddle
        {
            public Hand HeldBy = Hand.None;
            public event Action<Hand> HeldByChanged;

            public int ListenerCount => HeldByChanged?.GetInvocationList().Length ?? 0;

            public void ChangeHeldBy(Hand hand)
            {
                HeldBy = hand;
                HeldByChanged?.Invoke(hand);
            }

            public PaddleHoldFeed Feed => new PaddleHoldFeed(
                () => HeldBy,
                handler => HeldByChanged += handler,
                handler => HeldByChanged -= handler);
        }

        private sealed class FakeContinue
        {
            public event Action Pressed;

            public void Press() => Pressed?.Invoke();

            public ButtonFeed Feed => new ButtonFeed(handler => Pressed += handler, handler => Pressed -= handler);
        }

        private const Side LocalSide = Side.Near;
        private const int PracticePoints = 3;

        private FakePaddle _paddle;
        private FakeContinue _continue;
        private FakeContinue _backToMenu;
        private FakeMatch _match;
        private TutorialSignals _signals;

        [SetUp]
        public void SetUp()
        {
            _paddle = new FakePaddle();
            _continue = new FakeContinue();
            _backToMenu = new FakeContinue();
            _match = new FakeMatch();
            _signals = TutorialSignalFactory.Create(_paddle.Feed, _match.Feed, _continue.Feed, _backToMenu.Feed, LocalSide, PracticePoints);
            _signals.Observe();
        }

        private static int CountSatisfied(Framework.Sequencing.IStepCondition condition, Action raise)
        {
            var count = 0;
            condition.Satisfied += () => count++;
            condition.Arm();
            raise();
            condition.Disarm();
            return count;
        }

        [Test]
        public void Picking_up_the_paddle_with_the_right_hand_satisfies_the_paddle_held_signal()
        {
            Assert.AreEqual(1, CountSatisfied(_signals.PaddleHeld, () => _paddle.ChangeHeldBy(Hand.Right)));
        }

        [Test]
        public void Picking_up_the_paddle_with_the_left_hand_satisfies_the_paddle_held_signal()
        {
            Assert.AreEqual(1, CountSatisfied(_signals.PaddleHeld, () => _paddle.ChangeHeldBy(Hand.Left)));
        }

        [Test]
        public void Letting_go_of_the_paddle_does_not_satisfy_the_paddle_held_signal()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.PaddleHeld, () => _paddle.ChangeHeldBy(Hand.None)));
        }

        [Test]
        public void A_paddle_already_in_a_hand_satisfies_the_paddle_held_signal_on_arming()
        {
            _paddle.HeldBy = Hand.Left;

            Assert.AreEqual(1, CountSatisfied(_signals.PaddleHeld, () => { }));
        }

        [Test]
        public void An_empty_hand_does_not_satisfy_the_paddle_held_signal_on_arming()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.PaddleHeld, () => { }));
        }

        [Test]
        public void Disarming_the_paddle_held_signal_stops_listening_to_the_paddle()
        {
            _signals.PaddleHeld.Arm();
            Assert.AreEqual(1, _paddle.ListenerCount);

            _signals.PaddleHeld.Disarm();

            Assert.AreEqual(0, _paddle.ListenerCount);
        }

        [Test]
        public void A_local_hit_a_bounce_on_the_local_side_and_then_one_on_the_opponents_side_satisfies_the_serve_landed_signal()
        {
            Assert.AreEqual(1, CountSatisfied(_signals.ServeLanded, () =>
            {
                _match.Serve(LocalSide);
                _match.Bounce(LocalSide);
                _match.Bounce(Side.Far);
            }));
        }

        [Test]
        public void A_serve_that_skips_the_local_side_does_not_satisfy_the_serve_landed_signal()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.ServeLanded, () =>
            {
                _match.Serve(LocalSide);
                _match.Bounce(Side.Far);
                _match.Bounce(LocalSide);
                _match.Bounce(Side.Far);
            }));
        }

        [Test]
        public void A_serve_that_bounces_twice_on_the_local_side_does_not_satisfy_the_serve_landed_signal()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.ServeLanded, () =>
            {
                _match.Serve(LocalSide);
                _match.Bounce(LocalSide);
                _match.Bounce(LocalSide);
                _match.Bounce(Side.Far);
            }));
        }

        [Test]
        public void A_let_after_the_local_side_bounce_means_the_serve_must_be_hit_again()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.ServeLanded, () =>
            {
                _match.Serve(LocalSide);
                _match.Bounce(LocalSide);
                _match.CallLet();
                _match.Bounce(Side.Far);
            }));
        }

        [Test]
        public void An_opponent_serve_does_not_satisfy_the_serve_landed_signal()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.ServeLanded, () =>
            {
                _match.Serve(Side.Far);
                _match.Bounce(Side.Far);
                _match.Bounce(LocalSide);
            }));
        }

        [Test]
        public void A_serve_that_loses_the_point_does_not_satisfy_the_serve_landed_signal_later()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.ServeLanded, () =>
            {
                _match.Serve(LocalSide);
                _match.Bounce(LocalSide);
                _match.WinPoint(Side.Far);
                _match.Bounce(Side.Far);
            }));
        }

        [Test]
        public void Observing_the_shots_listens_for_hits_bounces_points_and_lets_and_stopping_releases_them()
        {
            _signals.StopObserving();
            _signals.Observe();
            Assert.AreEqual(2, _match.PaddleHitListenerCount);
            Assert.AreEqual(2, _match.TableBounceListenerCount);
            Assert.AreEqual(2, _match.PointWonListenerCount);
            Assert.AreEqual(2, _match.LetListenerCount);

            _signals.StopObserving();

            Assert.AreEqual(0, _match.PaddleHitListenerCount);
            Assert.AreEqual(0, _match.TableBounceListenerCount);
            Assert.AreEqual(0, _match.PointWonListenerCount);
            Assert.AreEqual(0, _match.LetListenerCount);
        }

        [Test]
        public void A_serve_landed_before_the_serve_signal_is_armed_satisfies_it_the_moment_it_is_armed()
        {
            _match.Serve(LocalSide);
            _match.Bounce(LocalSide);
            _match.Bounce(Side.Far);

            Assert.AreEqual(1, CountSatisfied(_signals.ServeLanded, () => { }));
        }

        [Test]
        public void A_return_landed_before_the_return_signal_is_armed_satisfies_it_the_moment_it_is_armed()
        {
            _match.Hit(LocalSide);
            _match.Bounce(Side.Far);

            Assert.AreEqual(1, CountSatisfied(_signals.ReturnLanded, () => { }));
        }

        [Test]
        public void A_serve_landed_before_does_not_satisfy_the_return_signal()
        {
            _match.Serve(LocalSide);
            _match.Bounce(LocalSide);
            _match.Bounce(Side.Far);

            Assert.AreEqual(0, CountSatisfied(_signals.ReturnLanded, () => { }));
        }

        [Test]
        public void A_return_landed_before_does_not_satisfy_the_serve_signal()
        {
            _match.Hit(LocalSide);
            _match.Bounce(Side.Far);

            Assert.AreEqual(0, CountSatisfied(_signals.ServeLanded, () => { }));
        }

        [Test]
        public void The_local_players_own_serve_never_counts_as_a_return_and_is_never_flagged_as_a_wrong_return()
        {
            var misses = CollectMisses((IShotMisses)_signals.ReturnLanded, _signals.ReturnLanded, () =>
            {
                _match.Serve(LocalSide);
                _match.Bounce(LocalSide);
                _match.Bounce(Side.Far);
            });

            CollectionAssert.IsEmpty(misses);
            Assert.AreEqual(0, CountSatisfied(_signals.ReturnLanded, () => { }));
        }

        [Test]
        public void A_return_never_counts_as_a_serve_and_is_never_flagged_as_a_wrong_serve()
        {
            var misses = CollectMisses((IShotMisses)_signals.ServeLanded, _signals.ServeLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.Bounce(Side.Far);
            });

            CollectionAssert.IsEmpty(misses);
            Assert.AreEqual(0, CountSatisfied(_signals.ServeLanded, () => { }));
        }

        [Test]
        public void Observing_twice_keeps_a_shot_already_in_the_air()
        {
            _match.Serve(LocalSide);
            _match.Bounce(LocalSide);

            _signals.Observe();
            _match.Bounce(Side.Far);

            Assert.AreEqual(1, CountSatisfied(_signals.ServeLanded, () => { }));
        }

        [Test]
        public void A_wrong_shot_made_before_the_signal_is_armed_flags_nothing()
        {
            _match.Hit(LocalSide);
            _match.Bounce(LocalSide);

            var misses = CollectMisses((IShotMisses)_signals.ReturnLanded, _signals.ReturnLanded, () => { });

            CollectionAssert.IsEmpty(misses);
        }

        [Test]
        public void A_local_hit_followed_by_a_bounce_on_the_opponents_side_satisfies_the_return_landed_signal()
        {
            Assert.AreEqual(1, CountSatisfied(_signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.Bounce(Side.Far);
            }));
        }

        [Test]
        public void A_bounce_on_the_opponents_side_without_a_local_hit_does_not_satisfy_the_return_landed_signal()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.ReturnLanded, () => _match.Bounce(Side.Far)));
        }

        [Test]
        public void A_local_hit_that_bounces_on_the_local_side_first_needs_another_hit_to_satisfy_the_return_landed_signal()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.Bounce(LocalSide);
                _match.Bounce(Side.Far);
            }));
        }

        [Test]
        public void A_local_hit_that_loses_the_point_does_not_satisfy_the_return_landed_signal_even_if_the_ball_lands_on_the_opponents_side()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.WinPoint(Side.Far);
                _match.Bounce(Side.Far);
            }));
        }

        [Test]
        public void A_local_hit_followed_by_an_opponent_hit_and_a_bounce_on_the_opponents_side_does_not_satisfy_the_return_landed_signal()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.Hit(Side.Far);
                _match.Bounce(Side.Far);
            }));
        }

        [Test]
        public void The_local_player_reaching_the_practice_points_satisfies_the_practice_finished_signal()
        {
            var satisfied = 0;
            _signals.PracticeFinished.Satisfied += () => satisfied++;
            _signals.PracticeFinished.Arm();

            _match.WinPoint(LocalSide);
            _match.WinPoint(Side.Far);
            _match.WinPoint(LocalSide);
            Assert.AreEqual(0, satisfied);

            _match.WinPoint(LocalSide);
            Assert.AreEqual(1, satisfied);
        }

        [Test]
        public void The_opponent_reaching_the_practice_points_first_also_satisfies_the_practice_finished_signal()
        {
            var satisfied = 0;
            _signals.PracticeFinished.Satisfied += () => satisfied++;
            _signals.PracticeFinished.Arm();

            _match.WinPoint(Side.Far);
            _match.WinPoint(Side.Far);
            _match.WinPoint(LocalSide);
            Assert.AreEqual(0, satisfied);

            _match.WinPoint(Side.Far);
            Assert.AreEqual(1, satisfied);
        }

        [Test]
        public void Disarming_the_practice_finished_signal_stops_listening_for_points()
        {
            _signals.StopObserving();
            _signals.PracticeFinished.Arm();
            Assert.AreEqual(1, _match.PointWonListenerCount);

            _signals.PracticeFinished.Disarm();

            Assert.AreEqual(0, _match.PointWonListenerCount);
        }

        private static System.Collections.Generic.List<TableHalf> CollectMisses(IShotMisses source, Framework.Sequencing.IStepCondition condition, Action raise)
        {
            var misses = new System.Collections.Generic.List<TableHalf>();
            source.Missed += misses.Add;
            condition.Arm();
            raise();
            condition.Disarm();
            return misses;
        }

        [Test]
        public void Pressing_continue_satisfies_the_continued_signal()
        {
            Assert.AreEqual(1, CountSatisfied(_signals.Continued, () => _continue.Press()));
        }

        [Test]
        public void Pressing_back_to_menu_satisfies_only_the_back_to_menu_signal()
        {
            Assert.AreEqual(1, CountSatisfied(_signals.BackToMenu, () => _backToMenu.Press()));
            Assert.AreEqual(0, CountSatisfied(_signals.Continued, () => _backToMenu.Press()));
        }

        [Test]
        public void A_serve_whose_first_bounce_is_on_the_opponents_side_flags_the_opponents_half()
        {
            var misses = CollectMisses((IShotMisses)_signals.ServeLanded, _signals.ServeLanded, () =>
            {
                _match.Serve(LocalSide);
                _match.Bounce(Side.Far);
            });

            CollectionAssert.AreEqual(new[] { TableHalf.Opponent }, misses);
        }

        [Test]
        public void A_return_that_bounces_on_the_local_side_flags_the_own_half()
        {
            var misses = CollectMisses((IShotMisses)_signals.ReturnLanded, _signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.Bounce(LocalSide);
            });

            CollectionAssert.AreEqual(new[] { TableHalf.Own }, misses);
        }

        [Test]
        public void A_return_that_goes_out_and_loses_the_point_flags_the_opponents_half()
        {
            var misses = CollectMisses((IShotMisses)_signals.ReturnLanded, _signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.WinPoint(Side.Far);
            });

            CollectionAssert.AreEqual(new[] { TableHalf.Opponent }, misses);
        }

        [Test]
        public void A_wrong_bounce_followed_by_the_lost_point_flags_only_once()
        {
            var misses = CollectMisses((IShotMisses)_signals.ReturnLanded, _signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.Bounce(LocalSide);
                _match.WinPoint(Side.Far);
            });

            Assert.AreEqual(1, misses.Count);
        }

        [Test]
        public void A_point_the_local_player_wins_after_hitting_flags_nothing()
        {
            var misses = CollectMisses((IShotMisses)_signals.ReturnLanded, _signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.WinPoint(LocalSide);
            });

            CollectionAssert.IsEmpty(misses);
        }

        [Test]
        public void A_serve_that_first_bounces_on_the_opponents_side_is_flagged_on_the_opponents_half_when_the_point_is_awarded_before_the_bounce_event_reaches_the_tutorial()
        {
            var misses = CollectMisses((IShotMisses)_signals.ServeLanded, _signals.ServeLanded, () =>
            {
                _match.Serve(LocalSide);
                _match.WinPoint(Side.Far, PointReason.ServeMissedOwnSide);
                _match.Bounce(Side.Far);
            });

            CollectionAssert.AreEqual(new[] { TableHalf.Opponent }, misses);
        }

        [Test]
        public void A_return_that_bounces_on_the_local_side_is_flagged_on_the_own_half_when_the_point_is_awarded_first()
        {
            var misses = CollectMisses((IShotMisses)_signals.ReturnLanded, _signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.WinPoint(Side.Far, PointReason.BouncedOnOwnSide);
                _match.Bounce(LocalSide);
            });

            CollectionAssert.AreEqual(new[] { TableHalf.Own }, misses);
        }

        [Test]
        public void A_bounce_and_a_lost_point_after_the_shot_was_satisfied_flag_nothing_and_do_not_throw()
        {
            var misses = CollectMisses((IShotMisses)_signals.ReturnLanded, _signals.ReturnLanded, () =>
            {
                _match.Hit(LocalSide);
                _match.Bounce(Side.Far);
                Assert.DoesNotThrow(() =>
                {
                    _match.Bounce(Side.Far);
                    _match.WinPoint(Side.Far);
                });
            });

            CollectionAssert.IsEmpty(misses);
        }
    }
}
