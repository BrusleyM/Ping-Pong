using System;
using System.Text;

namespace PingPong.Core
{
    public readonly struct RoomAnnouncement : IEquatable<RoomAnnouncement>
    {
        public const int MaxNameLength = 24;

        public readonly string Name;
        public readonly string Address;
        public readonly ushort Port;

        public RoomAnnouncement(string name, string address, ushort port)
        {
            Name = name;
            Address = address;
            Port = port;
        }

        public bool Equals(RoomAnnouncement other) => Name == other.Name && Address == other.Address && Port == other.Port;
        public override bool Equals(object obj) => obj is RoomAnnouncement other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Name, Address, Port);
    }

    public static class RoomWire
    {
        const string Magic = "PPM1";
        const char Separator = '\n';

        public static byte[] Encode(string name, ushort port)
        {
            string clean = (name ?? string.Empty).Replace(Separator, ' ');
            if (clean.Length > RoomAnnouncement.MaxNameLength) clean = clean.Substring(0, RoomAnnouncement.MaxNameLength);
            return Encoding.UTF8.GetBytes($"{Magic}{Separator}{clean}{Separator}{port}");
        }

        public static bool TryDecode(byte[] bytes, string senderAddress, out RoomAnnouncement room)
        {
            room = default;
            if (bytes == null || bytes.Length == 0 || bytes.Length > 128 || string.IsNullOrEmpty(senderAddress)) return false;
            string[] parts = Encoding.UTF8.GetString(bytes).Split(Separator);
            if (parts.Length != 3 || parts[0] != Magic || parts[1].Length == 0 || parts[1].Length > RoomAnnouncement.MaxNameLength) return false;
            if (!ushort.TryParse(parts[2], out ushort port) || port == 0) return false;
            room = new RoomAnnouncement(parts[1], senderAddress, port);
            return true;
        }
    }
}
