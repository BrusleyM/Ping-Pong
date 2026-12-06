using System;
using System.Collections.Generic;
using PingPong.Core;

namespace PingPong.Tests
{
    public sealed class FakeNetwork : INetworkMatch, IVoiceNetwork
    {
        public readonly List<StrikeCommand> Sent = new List<StrikeCommand>();

        public bool IsHost { get; set; }
        public bool PlayersCanPause { get; set; } = true;
        public float LateReturnSeconds { get; set; }
        public VoiceControls Voice { get; } = new VoiceControls();
        public readonly List<BallState> PublishedBalls = new List<BallState>();
        public bool IsConnected => true;
        public bool PeerIsReady { get; private set; }
        public string RoomName => "Room 1234";
        public string Build => "0.0.0";
        public string PeerName { get; private set; }
        public readonly List<string> NamesSent = new List<string>();
        public void SendName(string nickname) => NamesSent.Add(nickname);
        public event Action PeerNamed;
        public void ReceivePeerName(string name)
        {
            PeerName = name;
            PeerNamed?.Invoke();
        }
        public IReadOnlyList<RoomAnnouncement> Rooms => Array.Empty<RoomAnnouncement>();

        public bool StartHost() => false;
        public bool StartClient(string address) => true;
        public int Disconnects { get; private set; }
        public void Disconnect() => Disconnects++;
        public int RoomsReopened { get; private set; }
        public void ReopenRoom()
        {
            RoomsReopened++;
            IsHost = true;
            PeerIsReady = false;
        }
        public void StartSearching() { }
        public void StopSearching() { }
        public void SendReady() { }
        public readonly List<int> RematchRequestsSent = new List<int>();
        public void RequestRematch(int finishedMatchNumber) => RematchRequestsSent.Add(finishedMatchNumber);
        public event Action<int> RematchRequested;
        public readonly List<bool> PauseRequestsSent = new List<bool>();
        public void RequestPause(bool paused) => PauseRequestsSent.Add(paused);
        public event Action<bool> PauseRequested;
        public void ReceivePauseRequest(bool paused) => PauseRequested?.Invoke(paused);
        public void ReceiveRematchRequest(int finishedMatchNumber) => RematchRequested?.Invoke(finishedMatchNumber);
        public void PublishState(MatchSnapshot snapshot, BallState ball) => PublishedBalls.Add(ball);
        public void SendStrike(StrikeCommand strike) => Sent.Add(strike);
        public void Receive(MatchSnapshot snapshot, BallState ball) => StateReceived?.Invoke(snapshot, ball);

        public readonly List<PlayerPose> SentPoses = new List<PlayerPose>();
        public void SendPose(PlayerPose pose) => SentPoses.Add(pose);
        public void ReceivePose(PlayerPose pose) => PoseReceived?.Invoke(pose);

        public event Action<PlayerPose> PoseReceived;
        public event Action<MatchSnapshot, BallState> StateReceived;
        public event Action RoomsChanged { add { } remove { } }
        public event Action PeerConnected { add { } remove { } }
        public event Action PeerReady;
        public void ReceivePeerReady()
        {
            PeerIsReady = true;
            PeerReady?.Invoke();
        }
        public event Action Disconnected;
        public void Drop() => Disconnected?.Invoke();
        public event Action<StrikeCommand> StrikeReceived;
        public void ReceiveStrike(StrikeCommand strike) => StrikeReceived?.Invoke(strike);
    }
}
