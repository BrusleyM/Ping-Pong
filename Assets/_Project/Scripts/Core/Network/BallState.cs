using System;
using UnityEngine;

namespace PingPong.Core
{
    [Serializable]
    public struct BallState : IEquatable<BallState>
    {
        public Vector3 Position;
        public Vector3 Velocity;
        public int AnsweredStrike;

        public BallState(Vector3 position, Vector3 velocity, int answeredStrike = 0)
        {
            Position = position;
            Velocity = velocity;
            AnsweredStrike = answeredStrike;
        }

        public BallState Answering(int strikeNumber) => new BallState(Position, Velocity, strikeNumber);

        public bool Equals(BallState o) => Position == o.Position && Velocity == o.Velocity && AnsweredStrike == o.AnsweredStrike;
        public override bool Equals(object obj) => obj is BallState o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(Position, Velocity, AnsweredStrike);
    }
}
