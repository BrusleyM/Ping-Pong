using System;
using PingPong.Gameplay;

namespace PingPong.EditorTools
{
    public static class MenuNetworkWiring
    {
        public static event Action<NetworkBootstrap> LocalPlayWired;

        internal static void AnnounceLocalPlayWired(NetworkBootstrap bootstrap) => LocalPlayWired?.Invoke(bootstrap);
    }
}
