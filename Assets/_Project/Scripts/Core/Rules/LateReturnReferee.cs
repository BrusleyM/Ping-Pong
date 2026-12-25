using System;

namespace PingPong.Core
{
    public sealed class LateReturnReferee
    {
        readonly MatchRulesEngine _engine;
        Side _latePlayer = Side.None;
        Func<float> _grace;
        Countdown _verdict;
        Side _heldBounce;

        public LateReturnReferee(MatchRulesEngine engine)
        {
            _engine = engine;
            _engine.Changed += ForgetAVerdictNobodyOwes;
        }

        public bool IsHoldingAVerdict => _verdict.IsPending;

        public void WaitFor(Side latePlayer, Func<float> graceSeconds)
        {
            _latePlayer = latePlayer;
            _grace = graceSeconds;
        }

        public void StopWaiting()
        {
            _latePlayer = Side.None;
            _grace = null;
            Forget();
        }

        public void Forget() => _verdict.Cancel();

        public bool Ignores(Side toucher) => IsHoldingAVerdict && toucher != _latePlayer;

        public void RegisterHit(Side player, bool overTable)
        {
            if (Ignores(player)) return;
            _engine.RegisterHit(player, overTable);
        }

        public void RegisterTableBounce(Side side, float now)
        {
            if (IsHoldingAVerdict || (side == _latePlayer && TryHold(side, now))) return;
            _engine.RegisterTableBounce(side);
        }

        public void RegisterBallDead(float now)
        {
            if (IsHoldingAVerdict || TryHold(Side.None, now)) return;
            _engine.RegisterBallDead();
        }

        public void Tick(float now)
        {
            if (!_verdict.TryFinish(now)) return;
            if (_heldBounce.IsPlayer()) _engine.RegisterTableBounce(_heldBounce);
            else _engine.RegisterBallDead();
        }

        void ForgetAVerdictNobodyOwes()
        {
            if (!_engine.AwaitsReturnFrom(_latePlayer)) Forget();
        }

        bool TryHold(Side bounce, float now)
        {
            if (!_engine.AwaitsReturnFrom(_latePlayer)) return false;
            float seconds = _grace();
            if (seconds <= 0f) return false;
            _heldBounce = bounce;
            _verdict.Start(now, seconds);
            return true;
        }
    }
}
