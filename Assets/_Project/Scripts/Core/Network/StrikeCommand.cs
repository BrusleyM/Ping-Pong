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
        public int Number;

        public StrikeCommand(Side player, Vector3 from, Vector3 velocity, int number = 0)
        {
            Player = player;
            From = from;
            Velocity = velocity;
            Number = number;
        }

        public StrikeCommand Numbered(int number) => new StrikeCommand(Player, From, Velocity, number);
    }
}
