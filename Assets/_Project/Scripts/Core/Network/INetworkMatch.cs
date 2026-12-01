using System;

namespace PingPong.Core
{
    public interface INetworkMatch
    {
        bool IsHost { get; }

        void PublishState(MatchSnapshot snapshot, BallState ball);
        event Action<MatchSnapshot, BallState> StateReceived;

        void SendStrike(StrikeCommand strike);
        event Action<StrikeCommand> StrikeReceived;
    }
}
