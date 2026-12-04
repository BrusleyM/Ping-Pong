using PingPong.Core;
using UnityEngine;

namespace PingPong.Gameplay
{
    [DefaultExecutionOrder(-100)]
    public sealed class NetworkBootstrap : MonoBehaviour
    {
        [SerializeField] private Seam<INetworkMatch> _network;

        private void OnValidate()
        {
            Validation.Seam(_network, nameof(_network), this);
        }

        private void Awake()
        {
            var network = _network.Value;
            if (network == null)
            {
                return;
            }

            if (AppServices.Network != null && !ReferenceEquals(AppServices.Network, network))
            {
                Destroy(gameObject);
                return;
            }

            AppServices.Network = network;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (ReferenceEquals(AppServices.Network, _network.Value))
            {
                AppServices.Network = null;
            }
        }
    }
}
