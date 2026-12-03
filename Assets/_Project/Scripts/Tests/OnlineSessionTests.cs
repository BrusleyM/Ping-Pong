using System.Collections.Generic;
using System.Reflection;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Gameplay;
using UnityEditor;
using UnityEngine;

namespace PingPong.Tests
{
    public sealed class OnlineSessionTests
    {
        const string MatchPrefab = "Assets/_Project/Prefabs/Match.prefab";

        readonly List<GameObject> _created = new List<GameObject>();
        INetworkMatch _previousNetwork;
        FakeNetwork _network;
        MatchController _match;
        GameModeController _modes;
        int _matchesStarted;

        [SetUp]
        public void BuildAMatchWithAFriend()
        {
            var tableObject = new GameObject("Table");
            _created.Add(tableObject);
            tableObject.AddComponent<BoxCollider>().size = new Vector3(TableFrame.StandardWidth, 0.02f, TableFrame.StandardLength);
            var table = tableObject.AddComponent<PingPongTable>();
            Wire(table, "_top", tableObject.GetComponent<BoxCollider>());
            var matchObject = Object.Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(MatchPrefab));
            _created.Add(matchObject);
            _match = matchObject.GetComponent<MatchController>();
            Wire(_match.Ball, "_table", table);
            typeof(PingPongBall).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_match.Ball, null);
            _modes = matchObject.GetComponent<GameModeController>();
            _previousNetwork = AppServices.Network;
            _network = new FakeNetwork();
            AppServices.Network = _network;
            _matchesStarted = 0;
            _modes.MatchStarted += () => _matchesStarted++;
        }

        [TearDown]
        public void LeaveAndDestroyEverything()
        {
            _modes.LeaveOnline();
            AppServices.Network = _previousNetwork;
            foreach (var created in _created) Object.DestroyImmediate(created);
            _created.Clear();
        }

        [Test]
        public void TheHostPlayingAgainStartsAFreshGame()
        {
            HostAGameWithAPointPlayed();

            _modes.Restart();

            Assert.That(_match.Snapshot.PointsPlayed, Is.Zero);
            Assert.That(_match.Phase, Is.EqualTo(MatchPhase.WaitingForServe));
        }

        [Test]
        public void TheHostStartsAFreshGameWhenTheJoiningPlayerAsks()
        {
            HostAGameWithAPointPlayed();

            _network.ReceiveRematchRequest(_match.Snapshot.MatchNumber);

            Assert.That(_match.Snapshot.PointsPlayed, Is.Zero);
        }

        [Test]
        public void ARequestAboutAMatchAlreadyReplacedDoesNotRestartTheNewOne()
        {
            HostAGameWithAPointPlayed();
            int finished = _match.Snapshot.MatchNumber;
            _modes.Restart();
            int before = _matchesStarted;

            _network.ReceiveRematchRequest(finished);

            Assert.That(_matchesStarted, Is.EqualTo(before));
        }

        [Test]
        public void ARematchRequestBeforeTheFirstMatchStartsNothing()
        {
            _network.IsHost = true;
            _modes.ContinueOnline(OnlineRole.Host);

            _network.ReceiveRematchRequest(0);

            Assert.That(_matchesStarted, Is.Zero);
        }

        [Test]
        public void TheJoiningPlayerPlayingAgainAsksTheHostForANewGame()
        {
            _modes.ContinueOnline(OnlineRole.Client);

            _modes.Restart();

            Assert.That(_network.RematchRequestsSent.Count, Is.EqualTo(1));
        }

        [Test]
        public void TheJoiningPlayerHearsThatANewMatchStartedAfterAGameEnded()
        {
            _modes.ContinueOnline(OnlineRole.Client);
            Receive(MatchPhase.WaitingForServe, 1, 1);
            Receive(MatchPhase.GameOver, 1, 2);
            int before = _matchesStarted;

            Receive(MatchPhase.WaitingForServe, 2, 3);

            Assert.That(_matchesStarted, Is.EqualTo(before + 1));
        }

        [Test]
        public void TheJoiningPlayerHearsThatTheMatchWasRestartedHalfWayThrough()
        {
            _modes.ContinueOnline(OnlineRole.Client);
            Receive(MatchPhase.Rally, 1, 1);
            int before = _matchesStarted;

            Receive(MatchPhase.WaitingForServe, 2, 2);

            Assert.That(_matchesStarted, Is.EqualTo(before + 1));
        }

        [Test]
        public void ALateStateFromTheReplacedMatchIsNotAnnouncedAgain()
        {
            _modes.ContinueOnline(OnlineRole.Client);
            Receive(MatchPhase.Rally, 1, 1);
            Receive(MatchPhase.WaitingForServe, 2, 5);
            int before = _matchesStarted;

            Receive(MatchPhase.Rally, 1, 3);

            Assert.That(_matchesStarted, Is.EqualTo(before));
        }

        [Test]
        public void PlayingAgainAfterTheFriendLeftStartsAGameAgainstTheComputer()
        {
            HostAGameWithAPointPlayed();
            _network.Drop();

            _modes.Restart();

            Assert.That(_modes.Mode, Is.EqualTo(GameMode.Solo));
            Assert.That(_match.Phase, Is.EqualTo(MatchPhase.WaitingForServe));
        }

        [Test]
        public void WhenTheHostLeavesTheJoiningPlayerReopensTheRoom()
        {
            _modes.ContinueOnline(OnlineRole.Client);

            _network.Drop();

            Assert.That(_network.RoomsReopened, Is.EqualTo(1));
            Assert.That(_modes.OpenRoomName, Is.EqualTo(_network.RoomName));
        }

        [Test]
        public void AFriendJoiningTheReopenedRoomStartsAFreshGame()
        {
            _modes.ContinueOnline(OnlineRole.Client);
            _network.Drop();
            int before = _matchesStarted;

            _network.ReceivePeerReady();

            Assert.That(_modes.Mode, Is.EqualTo(GameMode.Online));
            Assert.That(_modes.IsWaitingForAFriend, Is.False);
            Assert.That(_matchesStarted, Is.EqualTo(before + 1));
            Assert.That(_match.Phase, Is.EqualTo(MatchPhase.WaitingForServe));
        }

        [Test]
        public void AVisitorDroppingBeforeTheyAreReadyLeavesTheRoomOpen()
        {
            HostAGameWithAPointPlayed();
            _network.Drop();

            _network.Drop();

            Assert.That(_network.RoomsReopened, Is.EqualTo(2));
            Assert.That(_modes.IsWaitingForAFriend, Is.True);
        }

        [Test]
        public void ChoosingTheComputerWhileWaitingClosesTheRoom()
        {
            HostAGameWithAPointPlayed();
            _network.Drop();

            _modes.Restart();
            int before = _matchesStarted;
            _network.ReceivePeerReady();

            Assert.That(_network.Disconnects, Is.EqualTo(1));
            Assert.That(_modes.Mode, Is.EqualTo(GameMode.Solo));
            Assert.That(_matchesStarted, Is.EqualTo(before));
        }

        [Test]
        public void LeavingForTheMenuWhileWaitingClosesTheRoom()
        {
            HostAGameWithAPointPlayed();
            _network.Drop();

            _modes.LeaveOnline();

            Assert.That(_network.Disconnects, Is.EqualTo(1));
            Assert.That(_modes.IsWaitingForAFriend, Is.False);
        }

        void HostAGameWithAPointPlayed()
        {
            _network.IsHost = true;
            _modes.ContinueOnline(OnlineRole.Host);
            _network.ReceivePeerReady();
            var snapshot = _match.Snapshot;
            snapshot.PointsPlayed = 1;
            snapshot.ScoreNear = 1;
            snapshot.Tick++;
            _match.ApplySnapshot(snapshot);
        }

        void Receive(MatchPhase phase, int matchNumber, int tick)
        {
            var snapshot = MatchSnapshot.Idle;
            snapshot.MatchNumber = matchNumber;
            snapshot.Phase = phase;
            snapshot.Server = Side.Near;
            snapshot.Tick = tick;
            _network.Receive(snapshot, new BallState(Vector3.up, Vector3.zero));
        }

        static void Wire(Object target, string field, Object value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).objectReferenceValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
