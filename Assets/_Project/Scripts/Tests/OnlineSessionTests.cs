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
            typeof(GameModeController).GetMethod("OnEnable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_modes, null);
            _previousNetwork = AppServices.Network;
            _network = new FakeNetwork();
            AppServices.Network = _network;
            _matchesStarted = 0;
            _modes.MatchStarted += () => _matchesStarted++;
        }

        [TearDown]
        public void LeaveAndDestroyEverything()
        {
            typeof(GameModeController).GetMethod("OnDisable", BindingFlags.Instance | BindingFlags.NonPublic).Invoke(_modes, null);
            AppServices.Network = _previousNetwork;
            AppServices.Replace(null, null);
            foreach (var created in _created) Object.DestroyImmediate(created);
            _created.Clear();
        }

        [Test]
        public void Voice_is_offered_only_while_playing_with_a_friend()
        {
            Assert.That(_modes.Voice, Is.Null);

            HostAGameWithAPointPlayed();
            Assert.That(_modes.Voice, Is.SameAs(_network.Voice));

            _modes.LeaveOnline();
            Assert.That(_modes.Voice, Is.Null);
        }

        [Test]
        public void The_mode_controller_stops_listening_to_voice_after_leaving()
        {
            int announcements = 0;
            _modes.VoiceChanged += () => announcements++;
            HostAGameWithAPointPlayed();
            _network.Voice.ToggleMicrophone();

            _modes.LeaveOnline();
            _network.Voice.ToggleMicrophone();

            Assert.That(announcements, Is.EqualTo(1));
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
        public void AfterAGameOneSidePlayingAgainWaitsForTheOther()
        {
            HostAGameThatHasBeenWon();
            int before = _matchesStarted;

            _modes.Restart();
            _modes.Restart();

            Assert.That(_matchesStarted, Is.EqualTo(before));
            Assert.That(_modes.RematchOfferedBy, Is.EqualTo(_modes.LocalPlayer));
        }

        [Test]
        public void AfterAGameTheJoiningPlayerAskingFirstWaitsForTheHost()
        {
            HostAGameThatHasBeenWon();
            int before = _matchesStarted;

            _network.ReceiveRematchRequest(_match.Snapshot.MatchNumber);

            Assert.That(_matchesStarted, Is.EqualTo(before));
            Assert.That(_modes.RematchOfferedBy, Is.EqualTo(_modes.LocalPlayer.Opponent()));
        }

        [Test]
        public void AFreshGameStartsOnceBothPlayersAskToPlayAgain()
        {
            HostAGameThatHasBeenWon();
            int before = _matchesStarted;

            _network.ReceiveRematchRequest(_match.Snapshot.MatchNumber);
            _modes.Restart();

            Assert.That(_matchesStarted, Is.EqualTo(before + 1));
            Assert.That(_modes.RematchOfferedBy, Is.EqualTo(Side.None));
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

        [Test]
        public void PausingASoloMatchStopsGameTimeAndResumingStartsIt()
        {
            _modes.StartSolo(0);

            _modes.SetPaused(true);
            float whilePaused = Time.timeScale;
            _modes.SetPaused(false);

            Assert.That(whilePaused, Is.Zero);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void NobodyCanHitTheBallWhileTheMatchIsPaused()
        {
            _modes.StartSolo(0);
            _modes.SetPaused(true);

            bool struck = _match.Strike(_match.Server, Vector3.up, Vector3.forward);

            Assert.That(struck, Is.False);
        }

        [Test]
        public void TheHostPausesWhenTheJoiningPlayerAsksAndEitherOfThemCanResume()
        {
            HostAGameWithAPointPlayed();

            _network.ReceivePauseRequest(true);
            bool pausedByTheFriend = _modes.IsPaused;
            _modes.SetPaused(false);

            Assert.That(pausedByTheFriend, Is.True);
            Assert.That(_modes.IsPaused, Is.False);
        }

        [Test]
        public void A_match_whose_network_forbids_pausing_keeps_running()
        {
            _network.PlayersCanPause = false;
            _modes.ContinueOnline(OnlineRole.Client);
            Receive(MatchPhase.Rally, 1, 1);

            _modes.SetPaused(true);

            Assert.That(_network.PauseRequestsSent, Is.Empty);
            Assert.That(_modes.IsPaused, Is.False);
            Assert.That(_modes.CanPause, Is.False);
        }

        [Test]
        public void A_host_on_a_network_that_forbids_pausing_ignores_both_players()
        {
            _network.PlayersCanPause = false;
            HostAGameWithAPointPlayed();

            _modes.SetPaused(true);
            bool pausedByTheHost = _modes.IsPaused;
            _network.ReceivePauseRequest(true);

            Assert.That(pausedByTheHost, Is.False);
            Assert.That(_modes.IsPaused, Is.False);
        }

        [Test]
        public void TheJoiningPlayerAsksTheHostInsteadOfPausingAlone()
        {
            _modes.ContinueOnline(OnlineRole.Client);
            Receive(MatchPhase.Rally, 1, 1);

            _modes.SetPaused(true);

            Assert.That(_network.PauseRequestsSent, Is.EqualTo(new[] { true }));
            Assert.That(_modes.IsPaused, Is.False);
        }

        [Test]
        public void TheJoiningPlayerFreezesAndResumesWhenTheHostSaysSo()
        {
            _modes.ContinueOnline(OnlineRole.Client);
            Receive(MatchPhase.Rally, 1, 1);

            Receive(MatchPhase.Rally, 1, 2, paused: true);
            float whilePaused = Time.timeScale;
            Receive(MatchPhase.Rally, 1, 3);

            Assert.That(whilePaused, Is.Zero);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void LosingTheFriendWhilePausedStartsGameTimeAgain()
        {
            HostAGameWithAPointPlayed();
            _modes.SetPaused(true);
            Assert.That(Time.timeScale, Is.Zero);

            _network.Drop();

            Assert.That(Time.timeScale, Is.EqualTo(1f));
            Assert.That(_modes.IsPaused, Is.False);
        }

        [Test]
        public void LosingTheHostWhileFrozenStartsGameTimeAgain()
        {
            _modes.ContinueOnline(OnlineRole.Client);
            Receive(MatchPhase.Rally, 1, 1);
            Receive(MatchPhase.Rally, 1, 2, paused: true);
            Assert.That(Time.timeScale, Is.Zero);

            _network.Drop();

            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void StartingANewMatchEndsThePause()
        {
            _modes.StartSolo(0);
            _modes.SetPaused(true);
            Assert.That(Time.timeScale, Is.Zero);

            _modes.Restart();

            Assert.That(_modes.IsPaused, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [Test]
        public void ThereIsNothingToPauseBeforeAMatchStarts()
        {
            _modes.SetPaused(true);

            Assert.That(_modes.IsPaused, Is.False);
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

        [Test]
        public void JoiningAFriendSendsThemOurName()
        {
            SaveOurNickname("Lerato");

            _modes.ContinueOnline(OnlineRole.Client);

            Assert.That(_network.NamesSent, Is.EqualTo(new[] { "Lerato" }));
        }

        [Test]
        public void AFriendJoiningTheReopenedRoomIsToldOurNameAgain()
        {
            SaveOurNickname("Lerato");
            HostAGameWithAPointPlayed();
            _network.Drop();

            _network.ReceivePeerReady();

            Assert.That(_network.NamesSent, Is.EqualTo(new[] { "Lerato", "Lerato" }));
        }

        [Test]
        public void AFriendWhoSentNoNameIsStillNotCalledTheComputer()
        {
            _modes.ContinueOnline(OnlineRole.Client);

            Assert.That(_modes.OpponentNickname, Is.EqualTo(GameModeController.UnnamedFriend));
        }

        [Test]
        public void TheFriendIsCalledByTheNameTheySend()
        {
            _modes.ContinueOnline(OnlineRole.Client);
            int changes = 0;
            _modes.Changed += () => changes++;

            _network.ReceivePeerName("Thabo");

            Assert.That(_modes.OpponentNickname, Is.EqualTo("Thabo"));
            Assert.That(changes, Is.EqualTo(1));
        }

        [Test]
        public void TheComputerHasNoNickname()
        {
            _network.ReceivePeerName("Thabo");
            _modes.StartSolo(0);

            Assert.That(_modes.OpponentNickname, Is.Null);
        }

        static void SaveOurNickname(string nickname)
        {
            var profile = new ProfileService(new InMemoryStore<PlayerProfile>());
            profile.TrySave(nickname, TeamColour.Red);
            AppServices.Replace(profile, null);
        }

        void HostAGameThatHasBeenWon()
        {
            HostAGameWithAPointPlayed();
            var snapshot = _match.Snapshot;
            snapshot.Phase = MatchPhase.GameOver;
            snapshot.Winner = Side.Near;
            snapshot.Tick++;
            _match.ApplySnapshot(snapshot);
        }

        void Receive(MatchPhase phase, int matchNumber, int tick, bool paused = false)
        {
            var snapshot = MatchSnapshot.Idle;
            snapshot.MatchNumber = matchNumber;
            snapshot.Paused = paused;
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
