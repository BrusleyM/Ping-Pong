using System;
using Framework.Sequencing;

namespace PingPong.Tutorial
{
    public sealed class RememberedShotCondition : IStepCondition, IShotMisses
    {
        private readonly LocalShotCondition _shot;
        private bool _observing;
        private bool _armed;
        private bool _happened;

        public RememberedShotCondition(LocalShotCondition shot)
        {
            _shot = shot;
            _shot.Satisfied += OnShotLanded;
            _shot.Missed += OnShotMissed;
        }

        public event Action Satisfied;
        public event Action<TableHalf> Missed;

        public void Observe()
        {
            if (_observing)
            {
                return;
            }

            _observing = true;
            _shot.Arm();
        }

        public void StopObserving()
        {
            _observing = false;
            _shot.Disarm();
        }

        public void Arm()
        {
            _armed = true;
            if (_happened)
            {
                Satisfied?.Invoke();
            }
        }

        public void Disarm() => _armed = false;

        private void OnShotLanded()
        {
            _happened = true;
            if (_armed)
            {
                Satisfied?.Invoke();
            }
        }

        private void OnShotMissed(TableHalf half)
        {
            if (_armed)
            {
                Missed?.Invoke(half);
            }
        }
    }
}
