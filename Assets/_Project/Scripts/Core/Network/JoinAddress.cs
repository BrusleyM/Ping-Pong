using System;
using System.Net;
using System.Net.Sockets;

namespace PingPong.Core
{
    public sealed class JoinAddress
    {
        const int FirstHost = 1;
        const int LastHost = 254;

        readonly string _prefix;
        readonly int _ownOctet;

        public JoinAddress(string ownAddress)
        {
            OwnAddress = ownAddress;
            IPAddress ip = null;
            IsAvailable = (ownAddress ?? string.Empty).Split('.').Length == 4 && IPAddress.TryParse(ownAddress, out ip) && ip.AddressFamily == AddressFamily.InterNetwork;
            if (!IsAvailable) return;
            byte[] octets = ip.GetAddressBytes();
            _ownOctet = octets[3];
            IsAvailable = _ownOctet >= FirstHost && _ownOctet <= LastHost;
            if (!IsAvailable) return;
            _prefix = $"{octets[0]}.{octets[1]}.{octets[2]}";
            LastOctet = _ownOctet;
            Step(1);
        }

        public string OwnAddress { get; }
        public bool IsAvailable { get; }
        public int LastOctet { get; private set; }
        public string Address => IsAvailable ? $"{_prefix}.{LastOctet}" : null;

        public void Step(int delta)
        {
            if (!IsAvailable) return;
            int span = LastHost - FirstHost + 1;
            int direction = delta < 0 ? -1 : 1;
            LastOctet = Wrap(LastOctet + delta, span);
            if (LastOctet == _ownOctet) LastOctet = Wrap(LastOctet + direction, span);
        }

        static int Wrap(int value, int span) => FirstHost + (((value - FirstHost) % span) + span) % span;
    }
}
