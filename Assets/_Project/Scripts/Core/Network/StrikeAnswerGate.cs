namespace PingPong.Core
{
    public sealed class StrikeAnswerGate
    {
        readonly float _answerTimeout;

        int _sent;
        int _awaited;
        int _latestAnswerSeen;
        float _waitedFor;

        public StrikeAnswerGate(float answerTimeout) => _answerTimeout = answerTimeout;

        public int NumberTheNextStrike()
        {
            _waitedFor = 0f;
            _awaited = ++_sent;
            return _awaited;
        }

        public void Wait(float deltaTime) => _waitedFor += deltaTime;

        public bool Admits(int answeredStrike, out bool answersOurStrike)
        {
            answersOurStrike = false;
            if (answeredStrike < _latestAnswerSeen) return false;
            _latestAnswerSeen = answeredStrike;
            if (_awaited == 0) return true;
            answersOurStrike = answeredStrike >= _awaited;
            if (!answersOurStrike && _waitedFor < _answerTimeout) return false;
            _awaited = 0;
            return true;
        }
    }
}
