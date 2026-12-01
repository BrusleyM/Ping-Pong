using System;
using UnityEngine;

namespace PingPong.Core
{
    [Serializable]
    public struct BallState : IEquatable<BallState>
    {
        public Vector3 Position;
        public Vector3 Velocity;

        public BallState(Vector3 position, Vector3 velocity)
        {
            Position = position;
            Velocity = velocity;
        }

        public bool Equals(BallState o) => Position == o.Position && Velocity == o.Velocity;
        public override bool Equals(object obj) => obj is BallState o && Equals(o);
        public override int GetHashCode() => HashCode.Combine(Position, Velocity);
    }
}
