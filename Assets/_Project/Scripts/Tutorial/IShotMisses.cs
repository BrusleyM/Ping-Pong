using System;

namespace PingPong.Tutorial
{
    public interface IShotMisses
    {
        event Action<TableHalf> Missed;
    }
}
