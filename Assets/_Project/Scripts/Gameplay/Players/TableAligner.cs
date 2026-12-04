using System;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Gameplay
{
    public enum TableAlignmentStep { Idle, MarkOwnEnd, MarkOtherEnd, Aligned, WrongLength }

    public sealed class TableAligner : MonoBehaviour
    {
        [SerializeField] Seam<IPlayerCommands> _commands;
        [SerializeField] Seam<IHeadTracking> _tracking;
        [SerializeField] MatchController _match;
        [SerializeField] GameModeController _modes;
        [SerializeField] Transform _rig;
        [SerializeField] Transform _leftHand;
        [SerializeField] Transform _rightHand;
        [SerializeField, Min(0.01f)] float _lengthTolerance = 0.25f;

        Vector3 _ownEnd;
        Pose _unaligned;

        public TableAlignmentStep Step { get; private set; }
        public bool IsMarking => Step == TableAlignmentStep.MarkOwnEnd || Step == TableAlignmentStep.MarkOtherEnd || Step == TableAlignmentStep.WrongLength;
        public event Action StepChanged;

        void OnValidate()
        {
            Validation.Seam(_commands, nameof(_commands), this);
            Validation.Seam(_tracking, nameof(_tracking), this);
            Validation.Require(_match, "the Match Controller", this);
            Validation.Require(_modes, "the Game Mode Controller", this);
            Validation.Require(_rig, "the camera rig", this);
            Validation.Require(_leftHand, "the left hand", this);
            Validation.Require(_rightHand, "the right hand", this);
        }

        void Awake() => _unaligned = RigPose();

        void OnEnable()
        {
            if (_commands.Value != null) _commands.Value.ConfirmPerformed += OnConfirm;
            if (_tracking.Value != null) _tracking.Value.Recentered += Forget;
        }

        void OnDisable()
        {
            if (_commands.Value != null) _commands.Value.ConfirmPerformed -= OnConfirm;
            if (_tracking.Value != null) _tracking.Value.Recentered -= Forget;
        }

        public void Begin() => MoveTo(TableAlignmentStep.MarkOwnEnd);

        public void Cancel()
        {
            if (IsMarking) MoveTo(TableAlignmentStep.Idle);
        }

        public void Mark(Vector3 point)
        {
            if (!IsMarking || !(_match.IsPaused || _match.Phase.AllowsRigMoves())) return;
            if (Step != TableAlignmentStep.MarkOtherEnd)
            {
                _ownEnd = point;
                MoveTo(TableAlignmentStep.MarkOtherEnd);
                return;
            }

            var table = _match.Table.Frame;
            var side = _modes.LocalPlayer;
            if (!TableAlignment.TryAlign(RigPose(), _ownEnd, point, table.PointOnSide(side, 0f, table.HalfLength),
                    table.PointOnSide(side.Opponent(), 0f, table.HalfLength), _lengthTolerance, out var aligned))
            {
                MoveTo(TableAlignmentStep.WrongLength);
                return;
            }

            Place(aligned);
            MoveTo(TableAlignmentStep.Aligned);
        }

        void Forget()
        {
            Place(_unaligned);
            MoveTo(TableAlignmentStep.Idle);
        }

        void OnConfirm(Hand hand)
        {
            if (IsMarking) Mark((hand == Hand.Left ? _leftHand : _rightHand).position);
        }

        Pose RigPose() => new Pose(_rig.position, _rig.rotation);

        void Place(Pose pose) => _rig.SetPositionAndRotation(new Vector3(pose.position.x, _rig.position.y, pose.position.z), pose.rotation);

        void MoveTo(TableAlignmentStep step)
        {
            Step = step;
            StepChanged?.Invoke();
        }
    }
}
