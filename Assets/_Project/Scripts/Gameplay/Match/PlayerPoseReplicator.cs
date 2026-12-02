using System;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Gameplay
{
    public sealed class PlayerPoseReplicator : MonoBehaviour
    {
        [SerializeField] MatchController _match;
        [SerializeField] Transform _head;
        [SerializeField] Transform _leftHand;
        [SerializeField] Transform _rightHand;
        [SerializeField] Transform _paddle;
        [SerializeField, Min(0.01f)] float _sendInterval = 1f / 30f;

        INetworkMatch _network;
        float _sinceSent;

        public event Action<PlayerPose> OpponentMoved;
        public event Action OpponentLeft;

        void OnValidate()
        {
            Validation.Require(_match, "the Match Controller", this);
            Validation.Require(_head, "the local head", this);
            Validation.Require(_leftHand, "the local left hand", this);
            Validation.Require(_rightHand, "the local right hand", this);
            Validation.Require(_paddle, "the local paddle", this);
        }

        void Awake() => enabled = false;

        public void Attach(INetworkMatch network)
        {
            Detach();
            _network = network;
            _network.PoseReceived += OnPoseReceived;
            enabled = true;
        }

        public void Detach()
        {
            if (_network == null) return;
            _network.PoseReceived -= OnPoseReceived;
            _network = null;
            enabled = false;
            OpponentLeft?.Invoke();
        }

        void OnDestroy() => Detach();

        void LateUpdate()
        {
            _sinceSent += Time.unscaledDeltaTime;
            if (_sinceSent < _sendInterval) return;
            _sinceSent %= _sendInterval;
            SendNow();
        }

        public void SendNow()
        {
            if (_network == null || !_network.IsConnected) return;
            _network.SendPose(AcrossTheCourt(new PlayerPose(PoseOf(_head), PoseOf(_leftHand), PoseOf(_rightHand), PoseOf(_paddle))));
        }

        void OnPoseReceived(PlayerPose pose) => OpponentMoved?.Invoke(AcrossTheCourt(pose));

        PlayerPose AcrossTheCourt(PlayerPose pose) =>
            CourtMirror.SeesTheOtherEnd(_network) ? CourtMirror.Mirror(pose, _match.Table.Frame) : pose;

        static Pose PoseOf(Transform source) => new Pose(source.position, source.rotation);
    }
}
