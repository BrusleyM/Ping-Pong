using System;
using UnityEngine;

namespace PingPong.Presentation
{
    [Serializable]
    public struct BodyStanceTuning
    {
        [Tooltip("Closest the body stands behind the end of the table, metres.")]
        public float TableClearance;
        [Tooltip("How far the wanted spot may drift between strokes before the body steps after it, metres.")]
        public float ComfortRadius;
        [Tooltip("Where the AI's resting spot sits relative to the feet: x towards the playing hand, y ahead.")]
        public Vector2 ReadyFromFeet;

        public static BodyStanceTuning Default => new BodyStanceTuning
        {
            TableClearance = 0.25f,
            ComfortRadius = 0.15f,
            ReadyFromFeet = new Vector2(0.25f, 0.3f)
        };
    }
}
