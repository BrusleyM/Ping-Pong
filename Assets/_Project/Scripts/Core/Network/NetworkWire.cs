using System.IO;
using UnityEngine;

namespace PingPong.Core
{
    public static class NetworkWire
    {
        public static byte[] Encode(MatchSnapshot s, BallState ball)
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write(s.Tick);
            w.Write((byte)s.Phase);
            w.Write((sbyte)s.Server);
            w.Write((sbyte)s.LastHitter);
            w.Write((sbyte)s.Winner);
            w.Write(s.ScoreNear);
            w.Write(s.ScoreFar);
            w.Write(s.IsServing);
            w.Write(s.ServeBounces);
            w.Write(s.ServeTouchedNet);
            w.Write(s.BouncesNear);
            w.Write(s.BouncesFar);
            w.Write(s.ServesThisTurn);
            w.Write(s.PointsPlayed);
            w.Write((sbyte)s.LastPointWinner);
            w.Write((byte)s.LastPointReason);
            w.Write(s.LetsPlayed);
            WriteVector(w, ball.Position);
            WriteVector(w, ball.Velocity);
            return stream.ToArray();
        }

        public static void Decode(byte[] bytes, out MatchSnapshot s, out BallState ball)
        {
            using var stream = new MemoryStream(bytes);
            using var r = new BinaryReader(stream);
            s = new MatchSnapshot
            {
                Tick = r.ReadInt32(),
                Phase = (MatchPhase)r.ReadByte(),
                Server = (Side)r.ReadSByte(),
                LastHitter = (Side)r.ReadSByte(),
                Winner = (Side)r.ReadSByte(),
                ScoreNear = r.ReadInt32(),
                ScoreFar = r.ReadInt32(),
                IsServing = r.ReadBoolean(),
                ServeBounces = r.ReadInt32(),
                ServeTouchedNet = r.ReadBoolean(),
                BouncesNear = r.ReadInt32(),
                BouncesFar = r.ReadInt32(),
                ServesThisTurn = r.ReadInt32(),
                PointsPlayed = r.ReadInt32(),
                LastPointWinner = (Side)r.ReadSByte(),
                LastPointReason = (PointReason)r.ReadByte(),
                LetsPlayed = r.ReadInt32(),
            };
            ball = new BallState(ReadVector(r), ReadVector(r));
        }

        public static byte[] Encode(StrikeCommand strike)
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write((sbyte)strike.Player);
            WriteVector(w, strike.From);
            WriteVector(w, strike.Velocity);
            return stream.ToArray();
        }

        public static StrikeCommand DecodeStrike(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            using var r = new BinaryReader(stream);
            return new StrikeCommand((Side)r.ReadSByte(), ReadVector(r), ReadVector(r));
        }

        static void WriteVector(BinaryWriter w, Vector3 v)
        {
            w.Write(v.x);
            w.Write(v.y);
            w.Write(v.z);
        }

        static Vector3 ReadVector(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }
}
