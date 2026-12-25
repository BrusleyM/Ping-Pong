using System;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Gameplay
{
    public enum BallContact { Net, DeadBall }

    public enum ImpactKind { Table, Paddle, Net, Other, Edge }

    /// <summary>Something the ball hit, for feedback (sound, effects). Speed is the impact speed, m/s.</summary>
    public readonly struct BallImpact
    {
        public readonly ImpactKind Kind;
        public readonly Vector3 Position;
        public readonly float Speed;

        public BallImpact(ImpactKind kind, Vector3 position, float speed)
        {
            Kind = kind;
            Position = position;
            Speed = speed;
        }
    }

    /// <summary>
    /// The live ball. Applies the shared flight model (gravity, drag, table bounce) to a Rigidbody and
    /// reports what it touches; it knows nothing about rules, players or feedback.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class PingPongBall : MonoBehaviour
    {
        [SerializeField] BallPhysicsProfile _physics;
        [Tooltip("The table this ball bounces on.")]
        [SerializeField] PingPongTable _table;
        [Tooltip("Colliders under these roots never end a rally (the player rig, hands).")]
        [SerializeField] Transform[] _ignoredRoots = Array.Empty<Transform>();

        public Rigidbody Body { get; private set; }
        public PingPongTable Table => _table;
        public BallFlightModel Model => _physics.Model;
        /// <summary>Which collisions end a rally. Defaults to static geometry outside the ignored roots.</summary>
        public IBallContactFilter ContactFilter { get; set; }

        /// <summary>The ball bounced on the playing surface.</summary>
        public event Action<Side> TableBounce;
        /// <summary>The ball touched the net, or something that ends the rally.</summary>
        public event Action<BallContact> OtherContact;
        /// <summary>Every contact (paddle, table, net, anything else), for sound and effects.</summary>
        public event Action<BallImpact> Impact;

        Vector3 _preVelocity;

        void Awake()
        {
            Body = GetComponent<Rigidbody>();
            Body.mass = _physics.Settings.Mass;
            Body.linearDamping = 0f;
            Body.useGravity = false; // gravity comes from the flight model, so predictions match
            Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Body.interpolation = RigidbodyInterpolation.Interpolate;
            ContactFilter ??= new StaticGeometryContactFilter(_ignoredRoots);
        }

        void OnValidate()
        {
            Validation.Require(_physics, "a Ball Physics Profile", this);
            Validation.RequireInScene(_table, "the Table", this);
        }

        void FixedUpdate()
        {
            if (_hover)
            {
                // Waiting to be served with physical paddles: a free body (a paddle can push it) that stays put until a
                // hit counts. Gravity and drag do not act on it.
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
                Body.position = _hoverAt;
                return;
            }
            if (Body.isKinematic) return;
            BallPhysicsSettings s = _physics.Settings;
            Vector3 v = Body.linearVelocity;
            Body.AddForce(s.Gravity + Model.DragAcceleration(v), ForceMode.Acceleration);
            if (v.sqrMagnitude > s.MaxSpeed * s.MaxSpeed) Body.linearVelocity = v.normalized * s.MaxSpeed;
            _preVelocity = Body.linearVelocity;
        }

        void OnCollisionEnter(Collision collision)
        {
            if (_table == null) return; // not wired (reported in OnValidate)
            React(collision.collider, collision.GetContact(0).normal.y, collision.relativeVelocity.magnitude);
        }

        void React(Collider other, float contactNormalY, float speed)
        {
            if (other == _table.Top)
            {
                TableSurface surface = TableSurfaces.Of(contactNormalY);
                if (surface != TableSurface.PlayingSurface)
                {
                    RaiseImpact(surface == TableSurface.Edge ? ImpactKind.Edge : ImpactKind.Other, speed);
                    return;
                }
                Body.linearVelocity = Model.BounceOffTable(_preVelocity);
                RaiseImpact(ImpactKind.Table, speed);
                TableBounce?.Invoke(_table.Frame.SideOf(transform.position));
            }
            else if (other == _table.Net)
            {
                RaiseImpact(ImpactKind.Net, speed);
                OtherContact?.Invoke(BallContact.Net);
            }
            else
            {
                RaiseImpact(other.attachedRigidbody != null ? ImpactKind.Paddle : ImpactKind.Other, speed);
                if (ContactFilter.IsDeadBallSurface(other)) OtherContact?.Invoke(BallContact.DeadBall);
            }
        }

        bool _hover;
        Vector3 _hoverAt;
        Vector3 _followedVelocity;

        public Vector3 TravelVelocity => Body.isKinematic ? _followedVelocity : Body.linearVelocity;

        /// <summary>Lets the ball fly after a counted hit (physical paddles); it keeps the velocity the contact gave it.</summary>
        internal void EndHover() => _hover = false;

        /// <summary>
        /// Freezes the ball in place (serve position). With 'hover' it is a free body pinned there instead, so a physical
        /// paddle can touch it; <see cref="EndHover"/> releases it.
        /// </summary>
        public void Hold(Vector3 position, bool hover = false)
        {
            _hover = hover;
            _followedVelocity = Vector3.zero;
            if (hover)
            {
                Body.isKinematic = false;
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
                _hoverAt = position;
                Body.position = position;
                transform.position = position;
                return;
            }
            if (!Body.isKinematic)
            {
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
            Body.isKinematic = true;
            Body.position = position;
            transform.position = position;
        }

        public BallState Capture() => new BallState(Body.position, Body.linearVelocity);

        public void Follow(BallState state)
        {
            Hold(state.Position);
            _followedVelocity = state.Velocity;
        }

        public void StopFollowing() => _followedVelocity = Vector3.zero;

        /// <summary>Releases the ball from 'position' with 'velocity'. Players strike through MatchController.Strike.</summary>
        internal void Launch(Vector3 position, Vector3 velocity, bool byPaddle = true)
        {
            _hover = false;
            Body.isKinematic = false;
            Body.position = position;
            transform.position = position;
            Body.linearVelocity = velocity;
            Body.angularVelocity = Vector3.zero;
            _preVelocity = velocity;
            if (byPaddle) RaiseImpact(ImpactKind.Paddle, velocity.magnitude);
        }

        void RaiseImpact(ImpactKind kind, float speed) => Impact?.Invoke(new BallImpact(kind, transform.position, speed));
    }

    /// <summary>Static geometry (no rigidbody) outside the ignored roots ends a rally: floor, walls, furniture.</summary>
    public sealed class StaticGeometryContactFilter : IBallContactFilter
    {
        readonly Transform[] _ignoredRoots;

        public StaticGeometryContactFilter(Transform[] ignoredRoots) => _ignoredRoots = ignoredRoots ?? Array.Empty<Transform>();

        public bool IsDeadBallSurface(Collider collider)
        {
            if (collider.attachedRigidbody != null) return false;
            Transform t = collider.transform;
            foreach (Transform root in _ignoredRoots)
                if (root != null && t.IsChildOf(root)) return false;
            return true;
        }
    }
}
