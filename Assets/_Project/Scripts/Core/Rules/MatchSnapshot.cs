using System;

namespace PingPong.Core
{
    /// <summary>
    /// The complete rules state of a match: plain, blittable data, so the network can send it and a
    /// client can rebuild the exact same state with <see cref="MatchRulesEngine.Restore"/>.
    /// The <see cref="MatchRules"/> are not included: they are fixed for a session, so the session
    /// (e.g. room properties) must carry them and both peers must build their engine with the same rules.
    /// </summary>
    [Serializable]
    public struct MatchSnapshot : IEquatable<MatchSnapshot>
    {
        public int Tick;
        public int MatchNumber;
        public bool Paused;
        public Side RematchOfferedBy;
        public MatchPhase Phase;
        public Side Server;
        public Side LastHitter;
        public Side Winner;
        public int ScoreNear;
        public int ScoreFar;
        /// <summary>Between the serve hit and the serve's second bounce.</summary>
        public bool IsServing;
        public int ServeBounces;
        /// <summary>The current serve has touched the net (a let if it then lands legally).</summary>
        public bool ServeTouchedNet;
        public int BouncesNear;
        public int BouncesFar;
        /// <summary>Serves already made by the current server in this turn.</summary>
        public int ServesThisTurn;
        /// <summary>Points awarded so far this match; increases by one per point, so peers can detect new points.</summary>
        public int PointsPlayed;
        public Side LastPointWinner;
        public PointReason LastPointReason;
        /// <summary>Lets called so far this match; increases by one per let, so peers can detect new lets.</summary>
        public int LetsPlayed;

        public static MatchSnapshot Idle => new MatchSnapshot
        {
            Phase = MatchPhase.FreePlay,
            Server = Side.Near,
            LastHitter = Side.None,
            Winner = Side.None,
            RematchOfferedBy = Side.None,
            LastPointWinner = Side.None,
            LastPointReason = PointReason.None,
        };

        public MatchSnapshot WithEndsSwapped()
        {
            MatchSnapshot swapped = this;
            swapped.Server = Server.Opponent();
            swapped.LastHitter = LastHitter.Opponent();
            swapped.Winner = Winner.Opponent();
            swapped.LastPointWinner = LastPointWinner.Opponent();
            swapped.RematchOfferedBy = RematchOfferedBy.Opponent();
            swapped.ScoreNear = ScoreFar;
            swapped.ScoreFar = ScoreNear;
            swapped.BouncesNear = BouncesFar;
            swapped.BouncesFar = BouncesNear;
            return swapped;
        }

        public int Score(Side side) => side == Side.Near ? ScoreNear : side == Side.Far ? ScoreFar : 0;
        public int Bounces(Side side) => side == Side.Near ? BouncesNear : side == Side.Far ? BouncesFar : 0;

        public bool Equals(MatchSnapshot o) =>
            Tick == o.Tick && MatchNumber == o.MatchNumber && Paused == o.Paused && Phase == o.Phase && Server == o.Server && LastHitter == o.LastHitter && Winner == o.Winner
            && ScoreNear == o.ScoreNear && ScoreFar == o.ScoreFar && IsServing == o.IsServing
            && ServeBounces == o.ServeBounces && BouncesNear == o.BouncesNear && BouncesFar == o.BouncesFar
            && ServesThisTurn == o.ServesThisTurn && PointsPlayed == o.PointsPlayed
            && LastPointWinner == o.LastPointWinner && LastPointReason == o.LastPointReason
            && ServeTouchedNet == o.ServeTouchedNet && LetsPlayed == o.LetsPlayed && RematchOfferedBy == o.RematchOfferedBy;

        public override bool Equals(object obj) => obj is MatchSnapshot o && Equals(o);

        public override int GetHashCode() =>
            HashCode.Combine(HashCode.Combine(HashCode.Combine(Tick, MatchNumber, Paused, RematchOfferedBy), Phase, Server, LastHitter, Winner, ScoreNear, ScoreFar),
                HashCode.Combine(IsServing, ServeBounces, BouncesNear, BouncesFar, ServesThisTurn,
                    HashCode.Combine(PointsPlayed, LastPointWinner, LastPointReason, ServeTouchedNet, LetsPlayed)));

        public override string ToString() => $"{Phase} {ScoreNear}-{ScoreFar} server={Server} last={LastHitter}";
    }
}
