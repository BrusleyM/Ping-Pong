using UnityEngine;

namespace PingPong.Core
{
    public sealed class FollowedBall
    {
        readonly BallFlightModel _model;
        readonly float _maxPrediction;
        readonly float _correctionSharpness;
        readonly float _snapDistance;
        readonly float _answeredEaseDistance;
        readonly float _restSpeed;

        BallState _predicted;
        Vector3 _correction;
        float _predictedFor;

        public FollowedBall(BallFlightModel model, float maxPrediction, float correctionSharpness, float snapDistance, float answeredEaseDistance, float restSpeed)
        {
            _model = model;
            _maxPrediction = maxPrediction;
            _correctionSharpness = correctionSharpness;
            _snapDistance = snapDistance;
            _answeredEaseDistance = answeredEaseDistance;
            _restSpeed = restSpeed;
        }

        public bool IsFollowing { get; private set; }

        public BallState Shown => new BallState(_predicted.Position + _correction, _predicted.Velocity);

        public void Receive(BallState state, Vector3 shownAt, bool answersOurStrike = false)
        {
            Vector3 gap = shownAt - state.Position;
            float easeWithin = answersOurStrike ? _answeredEaseDistance : _snapDistance;
            bool glide = IsMoving(state) && gap.sqrMagnitude < easeWithin * easeWithin;
            bool bouncedUnseen = IsFollowing && Bounced(_predicted.Velocity, state.Velocity);
            _correction = glide ? gap : Vector3.zero;
            if (bouncedUnseen) _correction.y = 0f;
            _predicted = state;
            _predictedFor = 0f;
            IsFollowing = true;
        }

        public void Advance(in TableFrame table, float deltaTime)
        {
            _correction *= Mathf.Exp(-_correctionSharpness * deltaTime);
            if (!IsMoving(_predicted)) return;
            float remaining = Mathf.Min(deltaTime, _maxPrediction - _predictedFor);
            while (remaining > 0f)
            {
                float step = Mathf.Min(remaining, _model.SimStep);
                Fly(table, step);
                _predictedFor += step;
                remaining -= step;
            }
        }

        public void Stop() => IsFollowing = false;

        void Fly(in TableFrame table, float step)
        {
            Vector3 position = _predicted.Position;
            Vector3 velocity = _predicted.Velocity;
            bool startedAboveThePlane = table.ToLocal(position).y > 0f;
            _model.Step(ref position, ref velocity, step);
            if (startedAboveThePlane && _model.TryBounce(table, ref position, ref velocity)) _correction.y = 0f;
            _predicted = new BallState(position, velocity);
        }

        static bool Bounced(Vector3 before, Vector3 after) =>
            before.y < 0f && after.y > 0f && before.x * after.x + before.z * after.z > 0f;

        bool IsMoving(BallState state) => state.Velocity.sqrMagnitude > _restSpeed * _restSpeed;
    }
}
