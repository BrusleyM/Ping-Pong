using System;
using System.Collections.Generic;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Platform.Network
{
    public abstract class PeerNetworkMatch : MonoBehaviour, INetworkMatch
    {
        protected const int MostPlayers = 2;

        public abstract bool PlayersCanPause { get; }
        public abstract bool IsHost { get; }
        public abstract bool IsConnected { get; }
        public abstract float LateReturnSeconds { get; }
        public abstract IReadOnlyList<RoomAnnouncement> Rooms { get; }
        public bool PeerIsReady { get; private set; }
        public string PeerName { get; private set; }
        public string RoomName { get; protected set; }
        public string Build => Application.version;

        public event Action RoomsChanged;
        public event Action PeerConnected;
        public event Action PeerReady;
        public event Action PeerNamed;
        public event Action Disconnected;
        public event Action<int> RematchRequested;
        public event Action<bool> PauseRequested;
        public event Action<MatchSnapshot, BallState> StateReceived;
        public event Action<StrikeCommand> StrikeReceived;
        public event Action<PlayerPose> PoseReceived;

        public abstract bool StartHost();
        public abstract bool StartClient(string address);
        public abstract void Disconnect();
        public abstract void ReopenRoom();
        public abstract void StartSearching();
        public abstract void StopSearching();

        public void PublishState(MatchSnapshot snapshot, BallState ball)
        {
            if (!IsHost || !IsConnected) return;
            Send(PeerMessage.State, NetworkWire.Encode(snapshot, ball), reliable: false);
        }

        public void SendPose(PlayerPose pose)
        {
            if (!IsConnected) return;
            Send(PeerMessage.Pose, NetworkWire.Encode(pose), reliable: false);
        }

        public void SendStrike(StrikeCommand strike) => SendToTheHost(PeerMessage.Strike, NetworkWire.Encode(strike));

        public void SendReady() => SendToTheHost(PeerMessage.Ready, Array.Empty<byte>());

        public void RequestRematch(int finishedMatchNumber) => SendToTheHost(PeerMessage.Rematch, NetworkWire.EncodeMatchNumber(finishedMatchNumber));

        public void RequestPause(bool paused) => SendToTheHost(PeerMessage.Pause, NetworkWire.EncodePause(paused));

        public void SendName(string nickname)
        {
            if (!IsConnected) return;
            Send(PeerMessage.Name, NetworkWire.EncodeName(nickname), reliable: true);
        }

        protected abstract void Send(PeerMessage message, byte[] payload, bool reliable);

        protected void Receive(PeerMessage message, byte[] payload)
        {
            switch (message)
            {
                case PeerMessage.State:
                    NetworkWire.Decode(payload, out MatchSnapshot snapshot, out BallState ball);
                    StateReceived?.Invoke(snapshot, ball);
                    break;
                case PeerMessage.Strike:
                    StrikeReceived?.Invoke(NetworkWire.DecodeStrike(payload));
                    break;
                case PeerMessage.Ready:
                    PeerIsReady = true;
                    PeerReady?.Invoke();
                    break;
                case PeerMessage.Pose:
                    PoseReceived?.Invoke(NetworkWire.DecodePose(payload));
                    break;
                case PeerMessage.Rematch:
                    RematchRequested?.Invoke(NetworkWire.DecodeMatchNumber(payload));
                    break;
                case PeerMessage.Pause:
                    PauseRequested?.Invoke(NetworkWire.DecodePause(payload));
                    break;
                case PeerMessage.Name:
                    PeerName = NetworkWire.DecodeName(payload);
                    PeerNamed?.Invoke();
                    break;
            }
        }

        protected void ForgetPeer()
        {
            PeerIsReady = false;
            PeerName = null;
        }

        protected static readonly System.Random Randomness = new System.Random();

        protected void AnnounceRoomsChanged() => RoomsChanged?.Invoke();

        protected void AnnouncePeerConnected() => PeerConnected?.Invoke();

        protected void AnnounceDisconnected() => Disconnected?.Invoke();

        void SendToTheHost(PeerMessage message, byte[] payload)
        {
            if (IsHost || !IsConnected) return;
            Send(message, payload, reliable: true);
        }
    }
}
