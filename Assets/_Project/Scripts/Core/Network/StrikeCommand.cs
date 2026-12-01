using System;
using UnityEngine;

namespace PingPong.Core
{
    [Serializable]
    public struct StrikeCommand
    {
        public Side Player;
        public Vector3 From;
        public Vector3 Velocity;

        public StrikeCommand(Side player, Vector3 from, Vector3 velocity)
        {
            Player = player;
            From = from;
            Velocity = velocity;
        }
    }
}
