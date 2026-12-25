using PingPong.Core;
using UnityEngine;

namespace PingPong.Gameplay
{
    [DefaultExecutionOrder(-100)]
    public sealed class NetworkBootstrap : MonoBehaviour
    {
        [SerializeField] private Seam<INetworkMatch> _local;
        [SerializeField] private Seam<INetworkMatch> _online;

        private bool _offered;

        private void OnValidate()
        {
            Validation.Seam(_local, nameof(_local), this);
        }

        private void Awake()
        {
            if (AppServices.HasNetworks)
            {
                Destroy(gameObject);
                return;
            }

            AppServices.OfferNetworks(_local.Value, _online.Value);
            _offered = true;
            DontDestroyOnLoad(gameObject);
        }

        private void OnDestroy()
        {
            if (_offered)
            {
                AppServices.WithdrawNetworks();
            }
        }
    }
}
