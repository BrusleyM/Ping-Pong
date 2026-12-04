using PingPong.Core;
using PingPong.Gameplay;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class OpponentBody : MonoBehaviour
    {
        private static readonly int MovementX = Animator.StringToHash("MovementX");
        private static readonly int MovementZ = Animator.StringToHash("MovementZ");

        [SerializeField] private MatchController _match;
        [SerializeField] private AIOpponent _ai;
        [SerializeField] private PaddleModel _paddle;
        [SerializeField] private OpponentBodyProfile _profile;
        [SerializeField] private Animator _animator;
        [SerializeField] private Transform _spine;
        [SerializeField] private Transform _upperArm;
        [SerializeField] private Transform _forearm;
        [SerializeField] private Transform _hand;
        [Tooltip("Child of the hand at the middle of the held handle: forward towards the blade, up along the blade's face.")]
        [SerializeField] private Transform _gripSocket;
        [SerializeField] private Renderer[] _renderers;
        [SerializeField] private Material _red;
        [SerializeField] private Material _blue;

        private float _floorHeight;
        private Vector3 _velocity;
        private Vector3 _bladeInRoot;
        private bool _placed;
        private StrokeKind _kind;
        private Vector3 _contact;
        private Vector3 _plannedPoint;
        private float _joinTurn;
        private float _contactTime = float.NegativeInfinity;
        private PaddleKey _shown;
        private Vector3 _joinPosition;
        private Quaternion _joinRotation = Quaternion.identity;

        private void OnValidate()
        {
            Validation.Require(_profile, "an Opponent Body Profile", this);
            Validation.Require(_paddle, "the opponent's Paddle Model", this);
            Validation.Require(_gripSocket, "a grip socket under the hand", this);
        }

        private void Start()
        {
            _ai.ActiveChanged += Show;
            TeamOutfit.Wear(_renderers, TeamColours.Opposite(AppServices.LocalTeam), _red, _blue);
            _floorHeight = transform.position.y;
            _bladeInRoot = Quaternion.Inverse(_paddle.transform.rotation) * (_paddle.Blade.position - _paddle.transform.position);
            Show(_ai.isActiveAndEnabled);
        }

        private void OnDestroy()
        {
            if (_ai != null) _ai.ActiveChanged -= Show;
        }

        private void Show(bool playing)
        {
            foreach (var renderer in _renderers)
            {
                if (renderer != null) renderer.forceRenderingOff = !playing;
            }

            foreach (var renderer in _paddle.GetComponentsInChildren<Renderer>(true))
            {
                renderer.forceRenderingOff = !playing;
            }

            _contactTime = float.NegativeInfinity;
            _shown = default;
            _joinPosition = Vector3.zero;
            _joinRotation = Quaternion.identity;
            _joinTurn = 0f;
            _placed = false;
            enabled = playing;
        }

        private bool InStroke
        {
            get
            {
                StrokeTiming timing = _profile.Timing;
                float since = Time.time - _contactTime;
                return since > -(timing.Swing + timing.Prepare) && since < timing.FollowThrough + timing.Recover;
            }
        }

        private void LateUpdate()
        {
            bool joining = ReadPlan();
            Follow();
            PaddleKey key = CurrentKey();

            Vector3 blade = transform.TransformPoint(key.Offset);
            Quaternion held = Quaternion.LookRotation(
                Vector3.ProjectOnPlane(transform.TransformDirection(key.BladeDirection), transform.TransformDirection(key.HandBack)),
                transform.TransformDirection(key.HandBack));
            float turn = key.TorsoTurn;
            Join(joining, ref blade, ref held, ref turn);
            _spine.rotation = Quaternion.AngleAxis(turn, Vector3.up) * _spine.rotation;

            Vector3 grip = blade - held * Vector3.forward * _profile.BladeToGrip - held * Vector3.up * _profile.HandleBehindFace;
            Quaternion handRotation = held * Quaternion.Inverse(_gripSocket.localRotation);
            Vector3 wrist = grip - handRotation * Vector3.Scale(_hand.lossyScale, _gripSocket.localPosition);
            LeanTowards(wrist);
            ReachFor(wrist);
            _hand.rotation = handRotation;
            PutPaddleInHand();
        }

        private bool ReadPlan()
        {
            if (!_ai.TryGetPlannedStrike(out Vector3 point, out float time, out bool connects)) return false;
            if (Mathf.Abs(time - _contactTime) < _profile.Timing.Swing && (point - _plannedPoint).sqrMagnitude < 0.01f) return false;
            _plannedPoint = point;
            Pose logical = _ai.PaddlePose;
            Vector3 bladeOffset = logical.rotation * _bladeInRoot;
            _contact = point + bladeOffset;
            _contactTime = time;
            float towardsHand = Vector3.Dot(_contact - transform.position, transform.right);
            _kind = towardsHand >= _profile.ForehandFrom ? StrokeKind.Forehand : StrokeKind.Backhand;
            if (!connects) _contact += transform.TransformDirection(_profile.MissOffset);
            return true;
        }

        private PaddleKey CurrentKey()
        {
            Vector3 chest = transform.InverseTransformPoint(_spine.position);
            PaddleKey ready = _profile.Ready.At(chest + _profile.Ready.Offset);
            if (!InStroke) return ready;
            return StrokeTimeline.Sample(ready, _profile.Of(_kind), _profile.Timing,
                transform.InverseTransformPoint(_contact), Time.time - _contactTime);
        }

        private void Join(bool joining, ref Vector3 blade, ref Quaternion held, ref float turn)
        {
            if (joining && _shown.BladeDirection != Vector3.zero)
            {
                _joinPosition = transform.TransformPoint(_shown.Offset) - blade;
                _joinRotation = transform.rotation * Quaternion.LookRotation(_shown.BladeDirection, _shown.HandBack) * Quaternion.Inverse(held);
                _joinTurn = _shown.TorsoTurn - turn;
            }

            float keep = Mathf.Exp(-_profile.JoinRate * Time.deltaTime);
            _joinPosition *= keep;
            _joinRotation = Quaternion.Slerp(Quaternion.identity, _joinRotation, keep);
            _joinTurn *= keep;
            blade += _joinPosition;
            turn += _joinTurn;
            held = _joinRotation * held;
            Quaternion toBody = Quaternion.Inverse(transform.rotation);
            _shown = new PaddleKey(transform.InverseTransformPoint(blade), toBody * (held * Vector3.forward), toBody * (held * Vector3.up), turn);
        }

        private void PutPaddleInHand()
        {
            Vector3 face = _gripSocket.up;
            Vector3 towardsBlade = _gripSocket.forward;
            Vector3 blade = _gripSocket.position + towardsBlade * _profile.BladeToGrip + face * _profile.HandleBehindFace;
            Pose held = _paddle.RootPoseFor(blade, face, towardsBlade);
            _paddle.transform.SetPositionAndRotation(held.position, held.rotation);
        }

        private void Follow()
        {
            BodyStanceTuning stance = _profile.Stance;
            bool moving = InStroke && Time.time <= _contactTime;
            Vector3 point = moving ? _contact : _ai.PaddlePose.position;
            Vector2 fromFeet = moving ? _profile.Of(_kind).ContactFromFeet : stance.ReadyFromFeet;
            Vector3 wanted = BodyStance.FeetFor(_match.Table.Frame, _ai.Player, point, _floorHeight, fromFeet, stance.TableClearance);
            if (!_placed)
            {
                transform.SetPositionAndRotation(wanted, BodyStance.Facing(_match.Table.Frame, _ai.Player));
                _placed = true;
            }

            Vector3 target = moving ? wanted : BodyStance.Step(transform.position, wanted, stance.ComfortRadius);
            float settle = moving ? BodyStance.SettleSeconds(_contactTime - Time.time, _profile.FollowSeconds) : _profile.FollowSeconds;
            transform.position = Vector3.SmoothDamp(transform.position, target, ref _velocity, settle, _profile.MaxSpeed);
            Vector3 stride = Vector3.ClampMagnitude(transform.InverseTransformDirection(_velocity) / _profile.FullRunSpeed, 1f);
            _animator.SetFloat(MovementX, stride.x, _profile.AnimationDampSeconds, Time.deltaTime);
            _animator.SetFloat(MovementZ, stride.z, _profile.AnimationDampSeconds, Time.deltaTime);
        }

        private void LeanTowards(Vector3 target)
        {
            float armLength = Vector3.Distance(_upperArm.position, _forearm.position) + Vector3.Distance(_forearm.position, _hand.position);
            float shortfall = Vector3.Distance(_upperArm.position, target) - armLength;
            if (shortfall <= 0f) return;
            Vector3 toShoulder = _upperArm.position - _spine.position;
            Vector3 toTarget = target - _spine.position;
            float needed = Mathf.Atan2(shortfall, toShoulder.magnitude) * Mathf.Rad2Deg;
            float angle = Mathf.Min(needed, _profile.MaxLean, Vector3.Angle(toShoulder, toTarget));
            _spine.rotation = Quaternion.AngleAxis(angle, Vector3.Cross(toShoulder, toTarget).normalized) * _spine.rotation;
        }

        private void ReachFor(Vector3 target)
        {
            Vector3 shoulder = _upperArm.position;
            TwoBoneReach reach = TwoBoneReach.Solve(shoulder,
                Vector3.Distance(shoulder, _forearm.position), Vector3.Distance(_forearm.position, _hand.position),
                target, transform.TransformDirection(_profile.ElbowBend));
            _upperArm.rotation = Quaternion.FromToRotation(_forearm.position - shoulder, reach.Middle - shoulder) * _upperArm.rotation;
            _forearm.rotation = Quaternion.FromToRotation(_hand.position - _forearm.position, reach.End - _forearm.position) * _forearm.rotation;
        }
    }
}
