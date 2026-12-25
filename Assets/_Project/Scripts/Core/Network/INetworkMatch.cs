using System;
using System.Collections.Generic;

namespace PingPong.Core
{
    public interface INetworkMatch
    {
        bool IsHost { get; }
        bool IsConnected { get; }
        bool PeerIsReady { get; }
        bool PlayersCanPause { get; }
        float LateReturnSeconds { get; }
        string RoomName { get; }
        string Build { get; }
        string PeerName { get; }
        IReadOnlyList<RoomAnnouncement> Rooms { get; }

        bool StartHost();
        bool StartClient(string address);
        void Disconnect();
        void ReopenRoom();
        void StartSearching();
        void StopSearching();
        void SendReady();
        void SendName(string nickname);
        void RequestRematch(int finishedMatchNumber);
        void RequestPause(bool paused);

        event Action RoomsChanged;
        event Action PeerConnected;
        event Action PeerReady;
        event Action PeerNamed;
        event Action Disconnected;
        event Action<int> RematchRequested;
        event Action<bool> PauseRequested;

        void PublishState(MatchSnapshot snapshot, BallState ball);
        event Action<MatchSnapshot, BallState> StateReceived;

        void SendStrike(StrikeCommand strike);
        event Action<StrikeCommand> StrikeReceived;

        void SendPose(PlayerPose pose);
        event Action<PlayerPose> PoseReceived;
    }
}
