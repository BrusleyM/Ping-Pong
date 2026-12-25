using System;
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
            w.Write(s.MatchNumber);
            w.Write(s.Paused);
            w.Write((sbyte)s.RematchOfferedBy);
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
            w.Write(ball.AnsweredStrike);
            return stream.ToArray();
        }

        public static void Decode(byte[] bytes, out MatchSnapshot s, out BallState ball)
        {
            using var stream = new MemoryStream(bytes);
            using var r = new BinaryReader(stream);
            s = new MatchSnapshot
            {
                Tick = r.ReadInt32(),
                MatchNumber = r.ReadInt32(),
                Paused = r.ReadBoolean(),
                RematchOfferedBy = (Side)r.ReadSByte(),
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
            ball = new BallState(ReadVector(r), ReadVector(r), r.ReadInt32());
        }

        public static byte[] EncodeName(string nickname) => System.Text.Encoding.UTF8.GetBytes(NicknameRules.Clean(nickname));

        public static string DecodeName(byte[] bytes) =>
            NicknameRules.Clean(new string(Array.FindAll(System.Text.Encoding.UTF8.GetString(bytes).ToCharArray(), IsShowableInAName)));

        static bool IsShowableInAName(char c) => c == ' ' || (c < 128 && char.IsLetterOrDigit(c));

        public static byte[] EncodePause(bool paused) => BitConverter.GetBytes(paused);

        public static bool DecodePause(byte[] bytes) => BitConverter.ToBoolean(bytes, 0);

        public static byte[] EncodeMatchNumber(int matchNumber) => BitConverter.GetBytes(matchNumber);

        public static int DecodeMatchNumber(byte[] bytes) => BitConverter.ToInt32(bytes, 0);

        public static byte[] Encode(StrikeCommand strike)
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            w.Write((sbyte)strike.Player);
            WriteVector(w, strike.From);
            WriteVector(w, strike.Velocity);
            w.Write(strike.Number);
            return stream.ToArray();
        }

        public static StrikeCommand DecodeStrike(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            using var r = new BinaryReader(stream);
            return new StrikeCommand((Side)r.ReadSByte(), ReadVector(r), ReadVector(r), r.ReadInt32());
        }

        public static byte[] Encode(PlayerPose player)
        {
            using var stream = new MemoryStream();
            using var w = new BinaryWriter(stream);
            WritePose(w, player.Head);
            WritePose(w, player.LeftHand);
            WritePose(w, player.RightHand);
            WritePose(w, player.Paddle);
            return stream.ToArray();
        }

        public static PlayerPose DecodePose(byte[] bytes)
        {
            using var stream = new MemoryStream(bytes);
            using var r = new BinaryReader(stream);
            return new PlayerPose(ReadPose(r), ReadPose(r), ReadPose(r), ReadPose(r));
        }

        static void WritePose(BinaryWriter w, Pose pose)
        {
            WriteVector(w, pose.position);
            w.Write(pose.rotation.x);
            w.Write(pose.rotation.y);
            w.Write(pose.rotation.z);
            w.Write(pose.rotation.w);
        }

        static Pose ReadPose(BinaryReader r) =>
            new Pose(ReadVector(r), new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()));

        static void WriteVector(BinaryWriter w, Vector3 v)
        {
            w.Write(v.x);
            w.Write(v.y);
            w.Write(v.z);
        }

        static Vector3 ReadVector(BinaryReader r) => new Vector3(r.ReadSingle(), r.ReadSingle(), r.ReadSingle());
    }
}
