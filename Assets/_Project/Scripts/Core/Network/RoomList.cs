using System.Collections.Generic;

namespace PingPong.Core
{
    public sealed class RoomList
    {
        readonly float _timeout;
        readonly List<RoomAnnouncement> _rooms = new List<RoomAnnouncement>();
        readonly List<float> _lastSeen = new List<float>();

        public RoomList(float timeoutSeconds) => _timeout = timeoutSeconds;

        public IReadOnlyList<RoomAnnouncement> Rooms => _rooms;

        public bool Hear(RoomAnnouncement room, float now)
        {
            for (int i = 0; i < _rooms.Count; i++)
            {
                if (_rooms[i].Address != room.Address || _rooms[i].Port != room.Port) continue;
                _lastSeen[i] = now;
                if (_rooms[i].Equals(room)) return false;
                _rooms[i] = room;
                return true;
            }
            _rooms.Add(room);
            _lastSeen.Add(now);
            return true;
        }

        public bool Forget(float now)
        {
            bool removed = false;
            for (int i = _rooms.Count - 1; i >= 0; i--)
            {
                if (now - _lastSeen[i] <= _timeout) continue;
                _rooms.RemoveAt(i);
                _lastSeen.RemoveAt(i);
                removed = true;
            }
            return removed;
        }

        public bool Clear()
        {
            bool had = _rooms.Count > 0;
            _rooms.Clear();
            _lastSeen.Clear();
            return had;
        }
    }
}
