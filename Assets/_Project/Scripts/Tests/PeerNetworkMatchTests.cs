using System.Collections.Generic;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Platform.Network;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class PeerNetworkMatchTests
    {
        sealed class WiredMatch : PeerNetworkMatch
        {
            public bool Host;
            public bool Connected = true;
            public WiredMatch Other;
            public readonly List<(PeerMessage Message, bool Reliable)> Sent = new List<(PeerMessage, bool)>();

            public override bool PlayersCanPause => true;
            public override float LateReturnSeconds => 0f;
            public override bool IsHost => Host;
            public override bool IsConnected => Connected;
            public override IReadOnlyList<RoomAnnouncement> Rooms => System.Array.Empty<RoomAnnouncement>();
            public override bool StartHost() => true;
            public override bool StartClient(string address) => true;
            public override void Disconnect() => ForgetPeer();
            public override void ReopenRoom() => ForgetPeer();
            public override void StartSearching() { }
            public override void StopSearching() { }

            protected override void Send(PeerMessage message, byte[] payload, bool reliable)
            {
                Sent.Add((message, reliable));
                Assert.That(PeerFrame.TryUnwrap(PeerFrame.Wrap(message, payload), out PeerMessage kind, out byte[] body), Is.True);
                Other.Receive(kind, body);
            }
        }

        WiredMatch _host;
        WiredMatch _joiner;

        [SetUp]
        public void WireTwoPlayers()
        {
            _host = new GameObject("host").AddComponent<WiredMatch>();
            _joiner = new GameObject("joiner").AddComponent<WiredMatch>();
            _host.Host = true;
            _host.Other = _joiner;
            _joiner.Other = _host;
        }

        [TearDown]
        public void RemoveThem()
        {
            Object.DestroyImmediate(_host.gameObject);
            Object.DestroyImmediate(_joiner.gameObject);
        }

        [Test]
        public void Only_the_host_publishes_state_and_it_travels_unreliably()
        {
            int received = 0;
            _joiner.StateReceived += (_, _) => received++;

            _joiner.PublishState(default, default);
            _host.PublishState(default, default);

            Assert.That(received, Is.EqualTo(1));
            Assert.That(_joiner.Sent, Is.Empty);
            Assert.That(_host.Sent, Is.EqualTo(new[] { (PeerMessage.State, false) }));
        }

        [Test]
        public void Requests_from_the_joiner_arrive_at_the_host_reliably()
        {
            int rematch = 0;
            bool paused = false;
            _host.RematchRequested += number => rematch = number;
            _host.PauseRequested += value => paused = value;

            _joiner.RequestRematch(4);
            _joiner.RequestPause(true);
            _host.RequestPause(true);

            Assert.That(rematch, Is.EqualTo(4));
            Assert.That(paused, Is.True);
            Assert.That(_joiner.Sent, Has.All.Matches<(PeerMessage Message, bool Reliable)>(sent => sent.Reliable));
            Assert.That(_host.Sent, Is.Empty);
        }

        [Test]
        public void A_ready_signal_marks_the_peer_ready_until_the_peer_is_forgotten()
        {
            _joiner.SendReady();
            Assert.That(_host.PeerIsReady, Is.True);

            _host.Disconnect();

            Assert.That(_host.PeerIsReady, Is.False);
        }

        [Test]
        public void A_nickname_arrives_and_is_announced()
        {
            string announced = null;
            _host.PeerNamed += () => announced = _host.PeerName;

            _joiner.SendName("Lerato");

            Assert.That(announced, Is.EqualTo("Lerato"));
        }

        [Test]
        public void Nothing_is_sent_while_nobody_is_connected()
        {
            _joiner.Connected = false;

            _joiner.SendReady();
            _joiner.SendName("Lerato");
            _joiner.SendPose(default);

            Assert.That(_joiner.Sent, Is.Empty);
        }

        [TestCase(new byte[0])]
        [TestCase(new byte[] { 200, 1 })]
        public void A_frame_without_a_known_message_is_rejected(byte[] frame)
        {
            Assert.That(PeerFrame.TryUnwrap(frame, out _, out _), Is.False);
        }
    }
}
