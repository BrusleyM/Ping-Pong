using Fusion;

namespace PingPong.Platform.Online
{
    public sealed class SessionRelay : SimulationBehaviour
    {
        public PhotonNetworkMatch Match { get; set; }

        [Rpc(Channel = RpcChannel.Unreliable, InvokeLocal = false)]
        public static void RpcDeliverUnreliably(NetworkRunner runner, [RpcTarget] PlayerRef target, byte[] frame, RpcInfo info = default)
        {
            if (runner.TryGetComponent(out SessionRelay relay)) relay.Match.Accept(runner, info.Source, frame);
        }
    }
}
