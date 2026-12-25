using NUnit.Framework;
using PingPong.Core;

namespace PingPong.Tests
{
    public sealed class StrikeAnswerGateTests
    {
        const float Timeout = 1.5f;

        StrikeAnswerGate _gate;

        [SetUp]
        public void OpenAGate() => _gate = new StrikeAnswerGate(Timeout);

        [Test]
        public void States_are_admitted_while_no_strike_is_awaiting_an_answer()
        {
            Assert.That(_gate.Admits(0, out bool answers), Is.True);
            Assert.That(answers, Is.False);
        }

        [Test]
        public void States_sent_before_the_host_saw_our_strike_are_held_back()
        {
            _gate.NumberTheNextStrike();

            Assert.That(_gate.Admits(0, out _), Is.False);
        }

        [Test]
        public void The_state_that_answers_our_strike_is_admitted_as_the_answer()
        {
            int strike = _gate.NumberTheNextStrike();

            Assert.That(_gate.Admits(strike, out bool answers), Is.True);
            Assert.That(answers, Is.True);
        }

        [Test]
        public void An_older_state_arriving_after_the_answer_is_rejected()
        {
            int strike = _gate.NumberTheNextStrike();
            _gate.Admits(strike, out _);

            Assert.That(_gate.Admits(strike - 1, out _), Is.False);
        }

        [Test]
        public void The_host_is_followed_again_when_no_answer_arrives_in_time()
        {
            _gate.NumberTheNextStrike();
            _gate.Wait(Timeout);

            Assert.That(_gate.Admits(0, out bool answers), Is.True);
            Assert.That(answers, Is.False);
        }

        [Test]
        public void Each_new_strike_waits_the_full_time_for_its_own_answer()
        {
            _gate.NumberTheNextStrike();
            _gate.Wait(Timeout);

            _gate.NumberTheNextStrike();

            Assert.That(_gate.Admits(1, out _), Is.False);
        }
    }
}
