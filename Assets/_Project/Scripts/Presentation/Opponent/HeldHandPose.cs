using System;
using UnityEngine;

namespace PingPong.Presentation
{
    public sealed class HeldHandPose : MonoBehaviour
    {
        [Serializable]
        private struct Joint
        {
            public Transform Bone;
            public Quaternion LocalRotation;
        }

        [SerializeField] private Joint[] _joints;

        private void LateUpdate()
        {
            foreach (var joint in _joints)
            {
                joint.Bone.localRotation = joint.LocalRotation;
            }
        }
    }
}
