using System;

namespace PingPong.Platform.Network
{
    public static class PeerFrame
    {
        public static byte[] Wrap(PeerMessage message, byte[] payload)
        {
            var frame = new byte[payload.Length + 1];
            frame[0] = (byte)message;
            Buffer.BlockCopy(payload, 0, frame, 1, payload.Length);
            return frame;
        }

        public static bool TryUnwrap(byte[] frame, out PeerMessage message, out byte[] payload)
        {
            message = default;
            payload = null;
            if (frame == null || frame.Length == 0 || !Enum.IsDefined(typeof(PeerMessage), frame[0])) return false;
            message = (PeerMessage)frame[0];
            payload = new byte[frame.Length - 1];
            Buffer.BlockCopy(frame, 1, payload, 0, payload.Length);
            return true;
        }
    }
}
