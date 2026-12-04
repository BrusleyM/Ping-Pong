using System;
using UnityEngine;

namespace PingPong.Presentation
{
    public enum StrokeKind { Forehand, Backhand }

    [Serializable]
    public struct PaddleKey
    {
        [Tooltip("Blade position in the body's space: from the chest for the ready pose, from the contact point otherwise.")]
        public Vector3 Offset;
        [Tooltip("Direction from the handle to the blade, in the body's space.")]
        public Vector3 BladeDirection;
        [Tooltip("Direction the back of the hand faces, in the body's space.")]
        public Vector3 HandBack;
        [Tooltip("Upper body turn, degrees, positive towards the playing hand.")]
        public float TorsoTurn;

        public PaddleKey(Vector3 offset, Vector3 bladeDirection, Vector3 handBack, float torsoTurn)
        {
            Offset = offset;
            BladeDirection = bladeDirection;
            HandBack = handBack;
            TorsoTurn = torsoTurn;
        }

        public PaddleKey At(Vector3 position) => new PaddleKey(position, BladeDirection, HandBack, TorsoTurn);

        public static PaddleKey Blend(in PaddleKey from, in PaddleKey to, float amount) => new PaddleKey(
            Vector3.Lerp(from.Offset, to.Offset, amount),
            Vector3.Slerp(from.BladeDirection.normalized, to.BladeDirection.normalized, amount),
            Vector3.Slerp(from.HandBack.normalized, to.HandBack.normalized, amount),
            Mathf.Lerp(from.TorsoTurn, to.TorsoTurn, amount));
    }

    [Serializable]
    public struct Stroke
    {
        [Tooltip("Where the ball is met, relative to the feet: x towards the playing hand, y ahead.")]
        public Vector2 ContactFromFeet;
        public PaddleKey Backswing;
        public PaddleKey Contact;
        public PaddleKey FollowThrough;

        public static Stroke Forehand => new Stroke
        {
            ContactFromFeet = new Vector2(0.48f, 0.36f),
            Backswing = new PaddleKey(new Vector3(0.18f, -0.12f, -0.28f), new Vector3(0.9f, -0.1f, 0.1f), new Vector3(0f, 0.4f, -1f), 30f),
            Contact = new PaddleKey(Vector3.zero, new Vector3(0.7f, 0.2f, 0.65f), new Vector3(-0.4f, 0.3f, -0.85f), 0f),
            FollowThrough = new PaddleKey(new Vector3(-0.32f, 0.26f, 0.08f), new Vector3(-0.35f, 0.75f, 0.55f), new Vector3(0.3f, 0.5f, -0.8f), -28f)
        };

        public static Stroke Backhand => new Stroke
        {
            ContactFromFeet = new Vector2(0.02f, 0.42f),
            Backswing = new PaddleKey(new Vector3(-0.08f, -0.08f, -0.18f), new Vector3(-0.85f, -0.1f, 0.35f), new Vector3(0.2f, 0.9f, 0.4f), -22f),
            Contact = new PaddleKey(Vector3.zero, new Vector3(-0.6f, 0.25f, 0.75f), new Vector3(0.65f, 0.35f, 0.65f), 0f),
            FollowThrough = new PaddleKey(new Vector3(0.24f, 0.18f, 0.12f), new Vector3(0.35f, 0.4f, 0.85f), new Vector3(0.85f, 0.4f, -0.35f), 18f)
        };
    }

    [Serializable]
    public struct StrokeTiming
    {
        [Min(0.05f)] public float Prepare;
        [Min(0.05f)] public float Swing;
        [Min(0.05f)] public float FollowThrough;
        [Min(0.05f)] public float Recover;

        public static StrokeTiming Default => new StrokeTiming { Prepare = 0.25f, Swing = 0.18f, FollowThrough = 0.18f, Recover = 0.35f };
    }
}
