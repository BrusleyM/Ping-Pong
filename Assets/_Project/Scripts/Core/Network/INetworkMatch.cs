using System;
using System.Collections.Generic;

namespace PingPong.Core
{
    public interface INetworkMatch
    {
        bool IsHost { get; }
        bool IsConnected { get; }
        bool PeerIsReady { get; }
        string RoomName { get; }
        IReadOnlyList<RoomAnnouncement> Rooms { get; }

        bool StartHost();
        bool StartClient(string address);
        void Disconnect();
        void StartSearching();
        void StopSearching();
        void SendReady();

        event Action RoomsChanged;
        event Action PeerConnected;
        event Action PeerReady;
        event Action Disconnected;

        void PublishState(MatchSnapshot snapshot, BallState ball);
        event Action<MatchSnapshot, BallState> StateReceived;

        void SendStrike(StrikeCommand strike);
        event Action<StrikeCommand> StrikeReceived;

        void SendPose(PlayerPose pose);
        event Action<PlayerPose> PoseReceived;
    }
}
