using PingPong.Core;
using PingPong.Gameplay;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class RemotePlayerView : MonoBehaviour
    {
        [SerializeField] private PlayerPoseReplicator _poses;
        [SerializeField] private GameObject _body;
        [SerializeField] private Transform _head;
        [SerializeField] private Transform _leftHand;
        [SerializeField] private Transform _rightHand;
        [SerializeField] private Transform _paddle;
        [SerializeField, Min(1f)] private float _followSharpness = 25f;

        private PlayerPose _latest;

        private void OnValidate()
        {
            Validation.Require(_poses, "the player pose replicator", this);
            Validation.Require(_body, "the opponent body", this);
            Validation.Require(_head, "the opponent head", this);
            Validation.Require(_leftHand, "the opponent left hand", this);
            Validation.Require(_rightHand, "the opponent right hand", this);
            Validation.Require(_paddle, "the opponent paddle", this);
        }

        private void OnEnable()
        {
            _poses.OpponentMoved += OnOpponentMoved;
            _poses.OpponentLeft += Hide;
        }

        private void OnDisable()
        {
            _poses.OpponentMoved -= OnOpponentMoved;
            _poses.OpponentLeft -= Hide;
        }

        private void Update()
        {
            if (_body.activeSelf)
            {
                MoveTowardsLatest(1f - Mathf.Exp(-_followSharpness * Time.unscaledDeltaTime));
            }
        }

        private void OnOpponentMoved(PlayerPose pose)
        {
            _latest = pose;
            if (_body.activeSelf)
            {
                return;
            }

            MoveTowardsLatest(1f);
            _body.SetActive(true);
        }

        private void Hide()
        {
            _body.SetActive(false);
        }

        private void MoveTowardsLatest(float share)
        {
            Move(_head, _latest.Head, share);
            Move(_leftHand, _latest.LeftHand, share);
            Move(_rightHand, _latest.RightHand, share);
            Move(_paddle, _latest.Paddle, share);
        }

        private static void Move(Transform part, Pose target, float share)
        {
            part.SetPositionAndRotation(
                Vector3.Lerp(part.position, target.position, share),
                Quaternion.Slerp(part.rotation, target.rotation, share));
        }
    }
}
