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
            public event Action<Side, PointReason> PointWon;

            public int PaddleHitListenerCount => PaddleHit?.GetInvocationList().Length ?? 0;
            public int PointWonListenerCount => PointWon?.GetInvocationList().Length ?? 0;

            public void Hit(Side side) => PaddleHit?.Invoke(side);
            public void WinPoint(Side side) => PointWon?.Invoke(side, default);

            public MatchFeed Feed => new MatchFeed(
                handler => PaddleHit += handler,
                handler => PaddleHit -= handler,
                handler => PointWon += handler,
                handler => PointWon -= handler);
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

        private const Side LocalSide = Side.Near;
        private const int PracticePoints = 3;

        private FakePaddle _paddle;
        private FakeMatch _match;
        private TutorialSignals _signals;

        [SetUp]
        public void SetUp()
        {
            _paddle = new FakePaddle();
            _match = new FakeMatch();
            _signals = TutorialSignalFactory.Create(_paddle.Feed, _match.Feed, LocalSide, PracticePoints);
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
        public void Only_a_hit_by_the_local_player_satisfies_the_ball_hit_signal()
        {
            Assert.AreEqual(0, CountSatisfied(_signals.BallHit, () => _match.Hit(Side.Far)));
            Assert.AreEqual(1, CountSatisfied(_signals.BallHit, () => _match.Hit(LocalSide)));
        }

        [Test]
        public void Disarming_the_ball_hit_signal_stops_listening_for_hits()
        {
            _signals.BallHit.Arm();
            Assert.AreEqual(1, _match.PaddleHitListenerCount);

            _signals.BallHit.Disarm();

            Assert.AreEqual(0, _match.PaddleHitListenerCount);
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
            _signals.PracticeFinished.Arm();
            Assert.AreEqual(1, _match.PointWonListenerCount);

            _signals.PracticeFinished.Disarm();

            Assert.AreEqual(0, _match.PointWonListenerCount);
        }
    }
}
