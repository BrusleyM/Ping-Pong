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
            _replicator.HostMatchStarted += () => _joins++;
        }

        [TearDown]
        public void DestroyTheMatch()
        {
            UnityEngine.Object.DestroyImmediate(_matchObject);
            UnityEngine.Object.DestroyImmediate(_tableObject);
        }

        [Test]
        public void AStrikeThatCrossesThePauseIsPlayedWhenTheHostResumes()
        {
            _network.IsHost = true;
            _replicator.Attach(_network, Side.Near);
            _match.StartMatch(Side.Far);
            _match.SetPaused(true);
            int before = _match.HitCount;

            _network.ReceiveStrike(new StrikeCommand(Side.Far, Frame.PointOnSide(Side.Far, 0f, 1.5f, 0.3f), Frame.Forward * -3f));
            _replicator.Tick(0f);
            int whilePaused = _match.HitCount;
            _match.SetPaused(false);
            _replicator.Tick(0f);

            Assert.That(whilePaused, Is.EqualTo(before));
            Assert.That(_match.HitCount, Is.EqualTo(before + 1));
        }

        [TestCase(5f, 0)]
        [TestCase(0f, 1)]
        public void The_host_waits_for_a_late_return_only_when_the_network_asks_for_it(float grace, int pointsPlayed)
        {
            _network.IsHost = true;
            _network.LateReturnSeconds = grace;
            _replicator.Attach(_network, Side.Near);
            _match.StartMatch(Side.Near);
            _match.Strike(Side.Near, Frame.PointOnSide(Side.Near, 0f, 1.5f, 0.3f), Frame.Forward * 3f);
            BounceOn(Side.Near);
            BounceOn(Side.Far);

            BounceOn(Side.Far);

            Assert.That(_match.Snapshot.PointsPlayed, Is.EqualTo(pointsPlayed));
        }

        [Test]
        public void A_late_strike_from_the_joining_player_keeps_the_rally_alive()
        {
            _network.IsHost = true;
            _network.LateReturnSeconds = 5f;
            _replicator.Attach(_network, Side.Near);
            _match.StartMatch(Side.Near);
            _match.Strike(Side.Near, Frame.PointOnSide(Side.Near, 0f, 1.5f, 0.3f), Frame.Forward * 3f);
            BounceOn(Side.Near);
            BounceOn(Side.Far);
            BounceOn(Side.Far);

            _network.ReceiveStrike(new StrikeCommand(Side.Far, Frame.PointOnSide(Side.Far, 0f, 1.5f, 0.3f), Frame.Forward * -3f));

            Assert.That(_match.LastHitter, Is.EqualTo(Side.Far));
            Assert.That(_match.Snapshot.PointsPlayed, Is.Zero);
        }

        void BounceOn(Side side) =>
            typeof(MatchController).GetMethod("OnTableBounce", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_match, new object[] { side });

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
        public void TheJoiningPlayerSeesTheBallKeepMovingBetweenHostUpdates()
        {
            _replicator.Attach(_network, Side.Near);
            _network.Receive(Serving(Side.Far, 1), new BallState(Frame.PointOnSide(Side.Far, 0f, 1.5f, 0.3f), Frame.Forward * -3f));
            var received = _match.Ball.transform.position;

            _replicator.Tick(1f / 90f);

            Assert.That(Vector3.Dot(_match.Ball.transform.position - received, Frame.Forward), Is.GreaterThan(0.02f));
        }

        [Test]
        public void TheJoiningPlayersOwnStrikeIsNotOverwrittenByTheNextTick()
        {
            _replicator.Attach(_network, Side.Near);
            _network.Receive(Serving(Side.Far, 1), new BallState(Frame.PointOnSide(Side.Far, 0f, 1.5f, 0.3f), Frame.Forward * -3f));

            _match.Strike(Side.Near, Frame.PointOnSide(Side.Near, 0f, 1.5f, 0.3f), Frame.Forward * 3f);
            _replicator.Tick(1f / 90f);

            Assert.That(_match.Ball.Body.isKinematic, Is.False);
        }

        [Test]
        public void A_host_state_from_before_our_serve_does_not_pull_the_ball_back()
        {
            var struckFrom = ServeAsTheJoiningPlayer();

            _replicator.Tick(1f);
            _network.Receive(Serving(Side.Far, 1), WaitingBall(0));

            Assert.That(Vector3.Distance(_match.Ball.Body.position, struckFrom), Is.LessThan(0.001f));
        }

        [Test]
        public void The_ball_follows_the_host_again_once_the_host_has_answered_our_serve()
        {
            var struckFrom = ServeAsTheJoiningPlayer();

            _network.Receive(Serving(Side.Far, 1), WaitingBall(_network.Sent[0].Number));

            Assert.That(Vector3.Distance(_match.Ball.Body.position, struckFrom), Is.GreaterThan(0.1f));
        }

        [Test]
        public void The_ball_follows_the_host_again_when_an_answer_never_comes()
        {
            var struckFrom = ServeAsTheJoiningPlayer();

            _replicator.Tick(2f);
            _network.Receive(Serving(Side.Far, 1), WaitingBall(0));

            Assert.That(Vector3.Distance(_match.Ball.Body.position, struckFrom), Is.GreaterThan(0.1f));
        }

        [Test]
        public void The_host_answers_the_number_of_the_strike_it_received()
        {
            _network.IsHost = true;
            _replicator.Attach(_network, Side.Near);
            _match.StartMatch(Side.Far);

            _network.ReceiveStrike(new StrikeCommand(Side.Far, Frame.PointOnSide(Side.Far, 0f, 1.5f, 0.3f), Frame.Forward * -3f, 7));
            _replicator.Tick(1f);

            Assert.That(_network.PublishedBalls[_network.PublishedBalls.Count - 1].AnsweredStrike, Is.EqualTo(7));
        }

        [Test]
        public void An_older_host_state_arriving_after_the_answer_does_not_move_the_ball()
        {
            var struckFrom = ServeAsTheJoiningPlayer();
            _network.Receive(Serving(Side.Far, 1), WaitingBall(_network.Sent[0].Number));
            var answeredAt = _match.Ball.Body.position;

            _network.Receive(Serving(Side.Far, 1), new BallState(CourtMirror.Mirror(new BallState(struckFrom, Vector3.zero), Frame).Position, Vector3.zero));

            Assert.That(Vector3.Distance(_match.Ball.Body.position, answeredAt), Is.LessThan(0.001f));
        }

        [Test]
        public void A_held_strike_dropped_by_a_new_match_is_still_answered()
        {
            _network.IsHost = true;
            _replicator.Attach(_network, Side.Near);
            _match.StartMatch(Side.Far);
            _match.SetPaused(true);
            _network.ReceiveStrike(new StrikeCommand(Side.Far, Frame.PointOnSide(Side.Far, 0f, 1.5f, 0.3f), Frame.Forward * -3f, 7));

            _match.StartMatch(Side.Far);
            _match.SetPaused(false);
            _replicator.Tick(1f);

            Assert.That(_network.PublishedBalls[_network.PublishedBalls.Count - 1].AnsweredStrike, Is.EqualTo(7));
        }

        Vector3 ServeAsTheJoiningPlayer()
        {
            _replicator.Attach(_network, Side.Near);
            _network.Receive(Serving(Side.Far, 1), WaitingBall(0));
            var from = Frame.PointOnSide(Side.Near, 0f, 1f, 0.5f);
            Assert.That(_match.Strike(Side.Near, from, Frame.Forward * 3f), Is.True);
            return from;
        }

        BallState WaitingBall(int answeredStrike) =>
            new BallState(CourtMirror.Mirror(new BallState(Frame.PointOnSide(Side.Near, 0f, 1.6f, 0.2f), Vector3.zero), Frame).Position, Vector3.zero, answeredStrike);

        [Test]
        public void AfterLeavingTheMatchTickingNoLongerMovesTheBall()
        {
            _replicator.Attach(_network, Side.Near);
            _network.Receive(Serving(Side.Far, 1), new BallState(Frame.PointOnSide(Side.Far, 0f, 1.5f, 0.3f), Frame.Forward * -3f));
            _replicator.Detach();
            var left = _match.Ball.transform.position;

            _replicator.Tick(1f / 90f);

            Assert.That(_match.Ball.transform.position, Is.EqualTo(left));
        }

        [Test]
        public void TheFirstHostStateNearTheShownBallIsEasedInRatherThanJumpedTo()
        {
            _replicator.Attach(_network, Side.Near);
            var shown = Frame.PointOnSide(Side.Near, 0f, 1f, 0.3f);
            _match.Ball.Hold(shown);

            _network.Receive(Serving(Side.Far, 1), new BallState(CourtMirror.Mirror(new BallState(shown + Frame.Forward * 0.2f, Vector3.zero), Frame).Position, Frame.Forward * -3f));

            Assert.That(Vector3.Distance(_match.Ball.transform.position, shown), Is.LessThan(0.001f));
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
    }
}
