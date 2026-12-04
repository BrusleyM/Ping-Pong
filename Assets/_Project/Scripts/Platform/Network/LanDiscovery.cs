using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using PingPong.Core;
using UnityEngine;

namespace PingPong.Platform.Network
{
    public sealed class LanDiscovery
    {
        const int DiscoveryPort = 7778;
        const float AnnounceInterval = 1f;
        const float RoomTimeout = 3.5f;

        readonly RoomList _rooms = new RoomList(RoomTimeout);

        UdpClient _sender;
#if UNITY_ANDROID && !UNITY_EDITOR
        AndroidJavaObject _multicastLock;
#endif
        UdpClient _listener;
        byte[] _announcement;
        float _nextAnnounce;

        public IReadOnlyList<RoomAnnouncement> Rooms => _rooms.Rooms;
        public bool IsAnnouncing => _announcement != null;
        public bool IsSearching => _listener != null;

        public event Action RoomsChanged;

        public void StartAnnouncing(string name, ushort gamePort, string build)
        {
            StopAnnouncing();
            try
            {
                _sender = new UdpClient { EnableBroadcast = true };
                _announcement = RoomWire.Encode(name, gamePort, build);
                _nextAnnounce = 0f;
            }
            catch (SocketException)
            {
                StopAnnouncing();
            }
        }

        public void StopAnnouncing()
        {
            _announcement = null;
            _sender?.Close();
            _sender = null;
        }

        public void StartSearching()
        {
            if (IsSearching) return;
            try
            {
                _listener = new UdpClient { ExclusiveAddressUse = false };
                _listener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                _listener.Client.Bind(new IPEndPoint(IPAddress.Any, DiscoveryPort));
                AcquireMulticastLock();
            }
            catch (SocketException)
            {
                StopSearching();
            }
        }

        public void StopSearching()
        {
            ReleaseMulticastLock();
            _listener?.Close();
            _listener = null;
            if (_rooms.Clear()) RoomsChanged?.Invoke();
        }

        public void Tick(float now)
        {
            Announce(now);
            Listen(now);
        }

        public void Close()
        {
            StopAnnouncing();
            StopSearching();
        }

        void Announce(float now)
        {
            if (_sender == null || now < _nextAnnounce) return;
            _nextAnnounce = now + AnnounceInterval;
            try
            {
                _sender.Send(_announcement, _announcement.Length, new IPEndPoint(IPAddress.Broadcast, DiscoveryPort));
                IPAddress directed = DirectedBroadcast();
                if (directed != null) _sender.Send(_announcement, _announcement.Length, new IPEndPoint(directed, DiscoveryPort));
            }
            catch (SocketException)
            {
            }
        }

        void Listen(float now)
        {
            if (_listener == null) return;
            bool changed = false;
            try
            {
                while (_listener.Available > 0)
                {
                    IPEndPoint sender = null;
                    byte[] bytes = _listener.Receive(ref sender);
                    if (RoomWire.TryDecode(bytes, sender.Address.ToString(), out RoomAnnouncement room)) changed |= _rooms.Hear(room, now);
                }
            }
            catch (SocketException)
            {
            }
            changed |= _rooms.Forget(now);
            if (changed) RoomsChanged?.Invoke();
        }

        static IPAddress DirectedBroadcast()
        {
            string local = FindLocalAddress();
            if (local == null || !IPAddress.TryParse(local, out IPAddress ip)) return null;
            byte[] octets = ip.GetAddressBytes();
            octets[3] = 255;
            return new IPAddress(octets);
        }

        internal static string FindLocalAddress()
        {
            try
            {
                using (var socket = new Socket(AddressFamily.InterNetwork, SocketType.Dgram, ProtocolType.Udp))
                {
                    socket.Connect("192.0.2.1", 65530);
                    return (socket.LocalEndPoint as IPEndPoint)?.Address.ToString();
                }
            }
            catch (SocketException)
            {
                return null;
            }
        }

        void AcquireMulticastLock()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                using (var wifi = activity.Call<AndroidJavaObject>("getSystemService", "wifi"))
                {
                    _multicastLock = wifi.Call<AndroidJavaObject>("createMulticastLock", "pingpong-rooms");
                    _multicastLock.Call("setReferenceCounted", false);
                    _multicastLock.Call("acquire");
                }
            }
            catch (Exception)
            {
                _multicastLock = null;
            }
#endif
        }

        void ReleaseMulticastLock()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try
            {
                _multicastLock?.Call("release");
            }
            catch (Exception)
            {
            }
            _multicastLock?.Dispose();
            _multicastLock = null;
#endif
        }
    }
}
