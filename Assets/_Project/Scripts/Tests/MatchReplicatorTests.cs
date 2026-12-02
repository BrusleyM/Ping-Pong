using System;
using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class MatchReplicatorTests
    {
        const string MatchPrefab = "Assets/_Project/Prefabs/Match.prefab";

        GameObject _tableObject;
        GameObject _matchObject;
        MatchController _match;
        MatchReplicator _replicator;
        FakeNetwork _network;
        int _joins;

        [SetUp]
        public void BuildAMatchOnATable()
        {
            _tableObject = new GameObject("Table");
            var top = _tableObject.AddComponent<BoxCollider>();
            top.size = new Vector3(TableFrame.StandardWidth, 0.02f, TableFrame.StandardLength);
            var table = _tableObject.AddComponent<PingPongTable>();
            Wire(table, "_top", top);

            _matchObject = UnityEngine.Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MatchPrefab));
            _match = _matchObject.GetComponent<MatchController>();
            _replicator = _matchObject.GetComponent<MatchReplicator>();
            var ball = _match.Ball;
            Wire(ball, "_table", table);
            typeof(PingPongBall).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(ball, null);
            _network = new FakeNetwork();
            _joins = 0;
            _replicator.HostMatchJoined += () => _joins++;
        }

        [TearDown]
        public void DestroyTheMatch()
        {
            UnityEngine.Object.DestroyImmediate(_matchObject);
            UnityEngine.Object.DestroyImmediate(_tableObject);
        }

        [Test]
        public void TheJoiningPlayerReceivesTheHostMatchFromTheirOwnEnd()
        {
            _replicator.Attach(_network, Side.Near);

            _network.Receive(Serving(Side.Far, 1), new BallState(Frame.PointOnSide(Side.Far, 0f, 1.5f, 0.3f), Frame.Forward * -3f));

            Assert.That(_match.Server, Is.EqualTo(Side.Near));
            Assert.That(Frame.SideOf(_match.Ball.transform.position), Is.EqualTo(Side.Near));
            Assert.That(_match.Ball.TravelVelocity, Is.EqualTo(Frame.Forward * 3f).Using(NearlyEqual.Instance));
        }

        [Test]
        public void AStrikeByTheJoiningPlayerIsSentAsAStrikeFromTheFarEnd()
        {
            _replicator.Attach(_network, Side.Near);
            _network.Receive(Serving(Side.Far, 1), default);

            _match.Strike(Side.Near, Frame.PointOnSide(Side.Near, 0f, 1.5f, 0.3f), Frame.Forward * 3f);

            Assert.That(_network.Sent.Count, Is.EqualTo(1));
            Assert.That(_network.Sent[0].Player, Is.EqualTo(Side.Far));
            Assert.That(Frame.SideOf(_network.Sent[0].From), Is.EqualTo(Side.Far));
            Assert.That(_network.Sent[0].Velocity, Is.EqualTo(Frame.Forward * -3f).Using(NearlyEqual.Instance));
        }

        [Test]
        public void TheHostMatchIsAnnouncedOnceWhenItFirstStarts()
        {
            _replicator.Attach(_network, Side.Near);

            _network.Receive(MatchSnapshot.Idle, default);
            Assert.That(_joins, Is.Zero);
            _network.Receive(Serving(Side.Near, 1), default);
            _network.Receive(Serving(Side.Near, 2), default);

            Assert.That(_joins, Is.EqualTo(1));
        }

        [Test]
        public void TheHostBallIsNeverHeldByStateArrivingFromTheNetwork()
        {
            _network.IsHost = true;
            _replicator.Attach(_network, Side.Near);
            var before = _match.Ball.transform.position;

            _network.Receive(Serving(Side.Near, 1), new BallState(Frame.PointOnSide(Side.Far, 0f, 1.5f, 0.3f), Frame.Forward * 3f));

            Assert.That(_match.Ball.transform.position, Is.EqualTo(before));
            Assert.That(_match.Ball.TravelVelocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void LeavingTheMatchForgetsTheSpeedOfTheFollowedBall()
        {
            _replicator.Attach(_network, Side.Near);
            _network.Receive(Serving(Side.Far, 1), new BallState(Frame.SurfaceCenter, Vector3.one));

            _replicator.Detach();

            Assert.That(_match.Ball.TravelVelocity, Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void LosingTheOtherPlayerKeepsTheComputerOpponentOffUntilANewGameIsChosen()
        {
            var modes = new GameObject("Modes").AddComponent<GameModeController>();
            var opponent = _matchObject.GetComponent<AIOpponent>();
            Wire(modes, "_match", _match);
            Wire(modes, "_ai", opponent);
            Wire(modes, "_replicator", _replicator);
            var previous = AppServices.Network;
            AppServices.Network = _network;
            var modesWhenToldItEnded = new System.Collections.Generic.List<GameMode>();
            modes.OnlineEnded += () => modesWhenToldItEnded.Add(modes.Mode);
            try
            {
                modes.ContinueOnline(OnlineRole.Client);

                _network.Drop();

                Assert.That(modesWhenToldItEnded, Is.EqualTo(new[] { GameMode.Solo }));
                Assert.That(opponent.enabled, Is.False);
            }
            finally
            {
                AppServices.Network = previous;
                UnityEngine.Object.DestroyImmediate(modes.gameObject);
            }
        }

        TableFrame Frame => _match.Table.Frame;

        static MatchSnapshot Serving(Side server, int tick)
        {
            MatchSnapshot snapshot = MatchSnapshot.Idle;
            snapshot.Tick = tick;
            snapshot.Phase = MatchPhase.WaitingForServe;
            snapshot.Server = server;
            return snapshot;
        }

        static void Wire(UnityEngine.Object target, string field, UnityEngine.Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        sealed class FakeNetwork : INetworkMatch
        {
            public readonly List<StrikeCommand> Sent = new List<StrikeCommand>();

            public bool IsHost { get; set; }
            public bool IsConnected => true;
            public bool PeerIsReady => false;
            public string RoomName => string.Empty;
            public IReadOnlyList<RoomAnnouncement> Rooms => Array.Empty<RoomAnnouncement>();

            public bool StartHost() => false;
            public bool StartClient(string address) => true;
            public void Disconnect() { }
            public void StartSearching() { }
            public void StopSearching() { }
            public void SendReady() { }
            public void PublishState(MatchSnapshot snapshot, BallState ball) { }
            public void SendStrike(StrikeCommand strike) => Sent.Add(strike);
            public void Receive(MatchSnapshot snapshot, BallState ball) => StateReceived?.Invoke(snapshot, ball);

            public event Action<MatchSnapshot, BallState> StateReceived;
            public event Action RoomsChanged { add { } remove { } }
            public event Action PeerConnected { add { } remove { } }
            public event Action PeerReady { add { } remove { } }
            public event Action Disconnected;
            public void Drop() => Disconnected?.Invoke();
            public event Action<StrikeCommand> StrikeReceived { add { } remove { } }
        }
    }
}
