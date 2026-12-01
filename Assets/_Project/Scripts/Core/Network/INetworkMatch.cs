using System;

namespace PingPong.Core
{
    public interface INetworkMatch
    {
        bool IsHost { get; }
        bool IsConnected { get; }
        string LocalAddress { get; }

        bool StartHost();
        bool StartClient(string address);
        void Disconnect();

        event Action PeerConnected;
        event Action Disconnected;

        void PublishState(MatchSnapshot snapshot, BallState ball);
        event Action<MatchSnapshot, BallState> StateReceived;

        void SendStrike(StrikeCommand strike);
        event Action<StrikeCommand> StrikeReceived;
    }
}
