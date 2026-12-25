using System;
using UnityEngine;

namespace PingPong.Core
{
    /// <summary>Timing and serve placement around the rules (the rules engine itself has no clock).</summary>
    [Serializable]
    public struct MatchPacing
    {
        [Tooltip("Pause after a point before the next serve, seconds.")] public float PointPause;
        [Tooltip("A rally with no paddle hit for this long ends as a dead ball, seconds.")] public float RallyTimeout;
        [Tooltip("Serve position: height above the table, metres.")] public float ServeHeight;
        [Tooltip("Serve position: distance behind the end line, metres.")] public float ServeBehind;
        [Tooltip("Below this height (relative to the surface) the ball is out of play, metres.")] public float DeadBelow;
        [Tooltip("Farther than this from the table centre the ball is out of play, metres.")] public float DeadBeyond;
        [Tooltip("A tossed serve that falls below this height without being hit is reset, metres.")] public float ServeResetBelow;

        public static MatchPacing Default => new MatchPacing
        {
            PointPause = 1.5f,
            RallyTimeout = 4f,
            ServeHeight = 0.3f,
            ServeBehind = 0.1f,
            DeadBelow = -1.2f,
            DeadBeyond = 8f,
            ServeResetBelow = -0.5f,
        };
    }

    /// <summary>How the player's paddle responds to the ball.</summary>
    [Serializable]
    public struct PaddleFeel
    {
        [Tooltip("Normal speed kept off the rubber, 0-1.")] public float Restitution;
        [Tooltip("Tangential speed kept off the rubber, 0-1.")] public float TangentialRetain;
        [Tooltip("0 = pure physics, 1 = always lands on the opponent's half.")] public float AimAssist;
        [Tooltip("Hard cap on return speed, m/s.")] public float MaxSpeed;
        [Tooltip("Minimum time between two hits, seconds.")] public float Cooldown;
        [Tooltip("Aim assist keeps its landing spot inside these margins.")] public LandingMargins AssistMargins;
        [Tooltip("Horizontal speed range the aim assist may use, m/s.")] public Vector2 AssistSpeed;
        [Tooltip("How the aim assist retries a shot that would hit the net.")] public NetClearRetry AssistNetRetry;
        [Tooltip("Slowest paddle speed towards the opponent that counts as serving, m/s.")] public float MinServeSpeed;

        public static PaddleFeel Default => new PaddleFeel
        {
            Restitution = 0.85f,
            TangentialRetain = 0.6f,
            AimAssist = 0.35f,
            MaxSpeed = 20f,
            Cooldown = 0.12f,
            AssistMargins = new LandingMargins(edge: 0.1f, fromNet: 0.3f, fromEnd: 0.12f),
            AssistSpeed = new Vector2(3f, 12f),
            AssistNetRetry = new NetClearRetry(attempts: 2, speedFalloff: 0.8f),
            MinServeSpeed = 0.8f,
        };
    }

    /// <summary>One AI difficulty level.</summary>
    [Serializable]
    public struct AIDifficulty
    {
        public string Name;
        [Tooltip("Seconds before the AI reacts to the player's hit.")] public float ReactionTime;
        [Tooltip("Paddle movement speed, m/s.")] public float MoveSpeed;
        [Tooltip("Horizontal speed range of returns, m/s.")] public Vector2 ShotSpeed;
        [Tooltip("Random aim error on the landing point, metres.")] public float AimError;
        [Tooltip("How deep into the opponent's half it aims, 0-1 (1 = end line).")] public Vector2 Depth;
        [Range(0f, 1f)] public float MissChance;

        public static AIDifficulty[] Defaults => new[]
        {
            new AIDifficulty { Name = "Easy", ReactionTime = 0.35f, MoveSpeed = 1.6f, ShotSpeed = new Vector2(3.5f, 4.5f), AimError = 0.25f, Depth = new Vector2(0.35f, 0.7f), MissChance = 0.15f },
            new AIDifficulty { Name = "Normal", ReactionTime = 0.22f, MoveSpeed = 2.6f, ShotSpeed = new Vector2(4.5f, 6.5f), AimError = 0.15f, Depth = new Vector2(0.45f, 0.85f), MissChance = 0.06f },
            new AIDifficulty { Name = "Hard", ReactionTime = 0.12f, MoveSpeed = 4f, ShotSpeed = new Vector2(6f, 9f), AimError = 0.08f, Depth = new Vector2(0.6f, 0.92f), MissChance = 0.02f },
        };
    }

    [Serializable]
    public struct AIStyle
    {
        public string Name;
        [Tooltip("Multiplies the level's reaction time; below 1 reacts sooner.")] public float ReactionScale;
        [Tooltip("Multiplies the level's paddle speed.")] public float MoveSpeedScale;
        [Tooltip("Multiplies the level's return speeds.")] public float ShotSpeedScale;
        [Tooltip("Multiplies the level's aim error.")] public float AimErrorScale;
        [Tooltip("Multiplies the level's miss chance.")] public float MissChanceScale;
        [Tooltip("Added to the level's target depth range, 0-1 of the half length (negative = shorter balls).")] public Vector2 DepthShift;
        [Tooltip("Multiplies how wide across the table returns are spread.")] public float AcrossScale;
        [Tooltip("Extra distance behind the end line the paddle waits at, metres.")] public float RestDepthExtra;

        public AIDifficulty Shape(AIDifficulty level) => new AIDifficulty
        {
            Name = level.Name,
            ReactionTime = level.ReactionTime * ReactionScale,
            MoveSpeed = level.MoveSpeed * MoveSpeedScale,
            ShotSpeed = level.ShotSpeed * ShotSpeedScale,
            AimError = level.AimError * AimErrorScale,
            Depth = new Vector2(Mathf.Clamp01(level.Depth.x + DepthShift.x), Mathf.Clamp01(level.Depth.y + DepthShift.y)),
            MissChance = Mathf.Clamp01(level.MissChance * MissChanceScale),
        };

        public static int NextIndex(int count, int previous, float unit)
        {
            if (count <= 1) return 0;
            unit = float.IsNaN(unit) ? 0f : Mathf.Clamp01(unit);
            if (previous < 0 || previous >= count) return Mathf.Min((int)(unit * count), count - 1);
            int slot = Mathf.Min((int)(unit * (count - 1)), count - 2);
            return slot >= previous ? slot + 1 : slot;
        }

        static AIStyle Neutral(string name) => new AIStyle
        {
            Name = name, ReactionScale = 1f, MoveSpeedScale = 1f, ShotSpeedScale = 1f, AimErrorScale = 1f,
            MissChanceScale = 1f, AcrossScale = 1f,
        };

        public static AIStyle[] Defaults
        {
            get
            {
                AIStyle allRounder = Neutral("All-Rounder");
                AIStyle defender = Neutral("Defender");
                defender.MoveSpeedScale = 1.15f;
                defender.ShotSpeedScale = 0.85f;
                defender.AimErrorScale = 0.7f;
                defender.MissChanceScale = 0.7f;
                defender.AcrossScale = 0.6f;
                defender.RestDepthExtra = 0.5f;
                AIStyle attacker = Neutral("Attacker");
                attacker.ReactionScale = 0.85f;
                attacker.ShotSpeedScale = 1.25f;
                attacker.AimErrorScale = 1.3f;
                attacker.MissChanceScale = 1.3f;
                attacker.DepthShift = new Vector2(0.1f, 0.05f);
                attacker.AcrossScale = 1.3f;
                AIStyle trickster = Neutral("Trickster");
                trickster.ReactionScale = 1.1f;
                trickster.ShotSpeedScale = 0.9f;
                trickster.DepthShift = new Vector2(-0.35f, 0.05f);
                trickster.AcrossScale = 1.6f;
                return new[] { allRounder, defender, attacker, trickster };
            }
        }
    }

    [Serializable]
    public struct AIMomentum
    {
        [Tooltip("Consecutive points in a row (won or lost) before the AI feels hot or cold.")] [Min(0)] public int StreakThreshold;
        [Tooltip("Reaction time multiplier while on a hot streak; below 1 reacts sooner.")] [Min(0f)] public float HotReactionScale;
        [Tooltip("Miss chance multiplier while on a hot streak.")] [Min(0f)] public float HotMissScale;
        [Tooltip("Reaction time multiplier while on a cold streak; above 1 hesitates.")] [Min(0f)] public float ColdReactionScale;
        [Tooltip("Miss chance multiplier while on a cold streak.")] [Min(0f)] public float ColdMissScale;
        [Tooltip("Random share of the reaction time added or removed on every return, 0-1.")] [Range(0f, 1f)] public float ReactionJitter;

        public static AIMomentum Default => new AIMomentum
        {
            StreakThreshold = 3,
            HotReactionScale = 0.9f,
            HotMissScale = 0.7f,
            ColdReactionScale = 1.25f,
            ColdMissScale = 1.5f,
            ReactionJitter = 0.25f,
        };

        public static int StreakAfter(int streak, bool aiWonPoint)
        {
            int step = aiWonPoint ? 1 : -1;
            return Math.Sign(streak) == step ? streak + step : step;
        }

        public AIDifficulty Apply(AIDifficulty level, int streak)
        {
            if (StreakThreshold <= 0 || Mathf.Abs(streak) < StreakThreshold) return level;
            bool hot = streak > 0;
            level.ReactionTime *= hot ? HotReactionScale : ColdReactionScale;
            level.MissChance = Mathf.Clamp01(level.MissChance * (hot ? HotMissScale : ColdMissScale));
            return level;
        }

        public float JitteredReaction(float reactionTime, float unit) => reactionTime * (1f + (unit * 2f - 1f) * ReactionJitter);
    }

    [Serializable]
    public struct AIAdaptation
    {
        [Tooltip("Largest skill shift either way, 0-1. 0 turns adaptation off.")] [Range(0f, 1f)] public float MaxOffset;
        [Tooltip("How far each point moves the skill shift, 0-1.")] [Range(0f, 1f)] public float PointStep;
        [Tooltip("Share of the reaction time removed at full positive shift, 0-1.")] [Range(0f, 1f)] public float ReactionSwing;
        [Tooltip("Share of the miss chance removed at full positive shift, 0-1.")] [Range(0f, 1f)] public float MissSwing;
        [Tooltip("Share of the paddle speed added at full positive shift, 0-0.5.")] [Range(0f, 0.5f)] public float SpeedSwing;

        public static AIAdaptation Default => new AIAdaptation
        {
            MaxOffset = 0.4f,
            PointStep = 0.05f,
            ReactionSwing = 0.15f,
            MissSwing = 0.3f,
            SpeedSwing = 0.12f,
        };

        const float MinReactionTime = 0.02f;
        const float MinSpeedShare = 0.25f;

        public float OffsetAfter(float offset, bool aiWonPoint)
        {
            float next = offset + (aiWonPoint ? -PointStep : PointStep);
            return Mathf.Clamp(next, -MaxOffset, MaxOffset);
        }

        public AIDifficulty Apply(AIDifficulty level, float offset)
        {
            float shift = Mathf.Clamp(offset, -MaxOffset, MaxOffset);
            level.ReactionTime = Mathf.Max(MinReactionTime, level.ReactionTime * (1f - ReactionSwing * shift));
            level.MissChance = Mathf.Clamp01(level.MissChance * (1f - MissSwing * shift));
            level.MoveSpeed = Mathf.Max(level.MoveSpeed * MinSpeedShare, level.MoveSpeed * (1f + SpeedSwing * shift));
            return level;
        }
    }

    /// <summary>AI behaviour shared by all difficulty levels.</summary>
    [Serializable]
    public struct AIBehaviour
    {
        [Tooltip("Max distance from the paddle at which the AI can still reach the ball, metres.")] public float Reach;
        [Tooltip("Delay before the AI serves, seconds.")] public float ServeDelay;
        [Tooltip("Serve horizontal speed range, m/s.")] public Vector2 ServeSpeed;
        [Tooltip("Paddle rest position: height above the table and distance behind the end line, metres.")] public Vector2 RestOffset;
        [Tooltip("Returns land inside these margins.")] public LandingMargins TargetMargins;
        [Tooltip("Share of the half-width returns are spread across, 0-1.")] public float AcrossSpread;
        [Tooltip("How a return that would hit the net is retried with more arc.")] public NetClearRetry NetRetry;
        [Tooltip("Serve: first bounce depth range on its own half, 0-1 of the half length.")] public Vector2 ServeFirstBounce;
        [Tooltip("Serve: share of the half-width the first bounce may be placed across, 0-1.")] public float ServeAcrossSpread;
        [Tooltip("Serve: minimum depth of the second bounce on the receiver's half, metres.")] public float ServeMinReceiverDepth;
        [Tooltip("Hits the ball as it drops through this height above the table, metres.")] public float ComfortHeight;
        [Tooltip("Stands this far behind the ball, away from the net, metres.")] public float BehindBall;
        [Tooltip("Swing animation: angle in degrees and recovery speed per second.")] public Vector2 Swing;

        public static AIBehaviour Default => new AIBehaviour
        {
            Reach = 0.3f,
            ServeDelay = 1.2f,
            ServeSpeed = new Vector2(2.8f, 4.2f),
            RestOffset = new Vector2(0.25f, 0.35f),
            TargetMargins = new LandingMargins(edge: 0.05f, fromNet: 0.2f, fromEnd: 0.05f),
            AcrossSpread = 0.6f,
            NetRetry = new NetClearRetry(attempts: 5, speedFalloff: 0.85f),
            ServeFirstBounce = new Vector2(0.4f, 0.7f),
            ServeAcrossSpread = 0.3f,
            ServeMinReceiverDepth = 0.15f,
            ComfortHeight = 0.3f,
            BehindBall = 0.04f,
            Swing = new Vector2(40f, 4f),
        };
    }
}
