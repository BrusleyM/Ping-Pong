using UnityEngine;

namespace PingPong.Presentation
{
    [CreateAssetMenu(menuName = "Ping Pong/Opponent Body Profile", fileName = "OpponentBody")]
    public sealed class OpponentBodyProfile : ScriptableObject
    {
        [SerializeField] private BodyStanceTuning _stance = BodyStanceTuning.Default;
        [SerializeField] private PaddleKey _ready = new PaddleKey(new Vector3(0.14f, 0.08f, 0.4f), new Vector3(-0.15f, 0.45f, 0.9f), new Vector3(1f, 0.2f, 0f), 0f);
        [SerializeField] private Stroke _forehand = Stroke.Forehand;
        [SerializeField] private Stroke _backhand = Stroke.Backhand;
        [SerializeField] private StrokeTiming _timing = StrokeTiming.Default;
        [Tooltip("Contact this far towards the playing hand from the body's middle, or further, is played forehand, metres.")]
        [SerializeField] private float _forehandFrom = 0.15f;
        [Tooltip("How far the blade passes from the ball when the opponent misses, in the body's own space.")]
        [SerializeField] private Vector3 _missOffset = new Vector3(0.16f, -0.16f, -0.08f);
        [Tooltip("Distance from the blade centre down the handle to where the hand holds it, metres.")]
        [SerializeField, Min(0f)] private float _bladeToGrip = 0.155f;
        [Tooltip("How far the middle of the handle sits behind the blade's face, metres.")]
        [SerializeField] private float _handleBehindFace = 0.024f;
        [Tooltip("Direction the elbow bends towards, in the body's own space.")]
        [SerializeField] private Vector3 _elbowBend = new Vector3(0.6f, -0.6f, -0.5f);
        [Tooltip("Most the upper body leans to reach a paddle beyond the arm, degrees.")]
        [SerializeField, Range(0f, 60f)] private float _maxLean = 35f;
        [SerializeField, Min(0f)] private float _followSeconds = 0.1f;
        [SerializeField, Min(0.1f)] private float _maxSpeed = 3.5f;
        [Tooltip("How quickly the arm joins a newly planned stroke from wherever it was.")]
        [SerializeField, Min(1f)] private float _joinRate = 14f;
        [Tooltip("Body speed that plays the run animation at full strength, metres per second.")]
        [SerializeField, Min(0.1f)] private float _fullRunSpeed = 2f;
        [SerializeField, Min(0f)] private float _animationDampSeconds = 0.1f;

        public BodyStanceTuning Stance => _stance;
        public PaddleKey Ready => _ready;
        public Stroke Of(StrokeKind kind) => kind == StrokeKind.Forehand ? _forehand : _backhand;
        public StrokeTiming Timing => _timing;
        public float ForehandFrom => _forehandFrom;
        public Vector3 MissOffset => _missOffset;
        public float BladeToGrip => _bladeToGrip;
        public float HandleBehindFace => _handleBehindFace;
        public Vector3 ElbowBend => _elbowBend;
        public float MaxLean => _maxLean;
        public float FollowSeconds => _followSeconds;
        public float MaxSpeed => _maxSpeed;
        public float JoinRate => _joinRate;
        public float FullRunSpeed => _fullRunSpeed;
        public float AnimationDampSeconds => _animationDampSeconds;
    }
}
