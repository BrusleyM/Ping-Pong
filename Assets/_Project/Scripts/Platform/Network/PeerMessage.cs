namespace PingPong.Platform.Network
{
    public enum PeerMessage : byte
    {
        State,
        Strike,
        Ready,
        Pose,
        Rematch,
        Pause,
        Name
    }
}
