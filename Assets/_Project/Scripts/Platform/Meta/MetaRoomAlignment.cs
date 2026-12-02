using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using Meta.XR.BuildingBlocks;
using PingPong.Core;
using PingPong.Gameplay;
using UnityEngine;

namespace PingPong.Platform.Meta
{
    public sealed class MetaRoomAlignment : MonoBehaviour, IRoomAlignment
    {
        private enum Mode { None, Sharing, Finding }

        private const string SessionTag = "PPM1";

        [SerializeField] private SharedSpatialAnchorCore _anchors;
        [SerializeField] private Transform _playSpace;
        [SerializeField] private Seam<IHeadTracking> _tracking;
        [SerializeField] private GameObject _marker;
        [SerializeField] private float _discoveryTimeoutSeconds = 30f;
        [SerializeField] private float _loadRetrySeconds = 2f;
        [SerializeField] private int _loadAttempts = 6;

        private readonly List<OVRSpatialAnchor> _loaded = new List<OVRSpatialAnchor>();
        private Task _sessionStopped = Task.CompletedTask;
        private Pose _unalignedPlaySpace;
        private OVRSpatialAnchor _created;
        private OVRSpatialAnchor _alignedTo;
        private Mode _mode;
        private Guid _group;
        private int _attemptsLeft;
        private bool _advertising;
        private bool _discovering;
        private int _run;

        public event Action<RoomAlignmentStatus, string> Changed;

        private void OnValidate()
        {
            Validation.Require(_anchors, "the Shared Spatial Anchor Core block", this);
            Validation.Require(_playSpace, "the play space above the camera rig", this);
            Validation.Require(_marker, "the alignment marker", this);
            Validation.Seam(_tracking, nameof(_tracking), this);
        }

        private void Awake()
        {
            _unalignedPlaySpace = new Pose(_playSpace.position, _playSpace.rotation);
        }

        private void OnEnable()
        {
            _anchors.OnSpatialAnchorsShareToGroupCompleted.AddListener(OnShared);
            _anchors.OnSharedSpatialAnchorsLoadCompleted.AddListener(OnLoaded);
            OVRColocationSession.ColocationSessionDiscovered += OnFound;
            if (_tracking.Value != null)
            {
                _tracking.Value.Recentered += Realign;
            }
        }

        private void OnDisable()
        {
            Stop();
            _anchors.OnSpatialAnchorsShareToGroupCompleted.RemoveListener(OnShared);
            _anchors.OnSharedSpatialAnchorsLoadCompleted.RemoveListener(OnLoaded);
            OVRColocationSession.ColocationSessionDiscovered -= OnFound;
            if (_tracking.Value != null)
            {
                _tracking.Value.Recentered -= Realign;
            }
        }

        public void Share()
        {
            Stop();
            _mode = Mode.Sharing;
            Report(RoomAlignmentStatus.Working, "Creating the anchor. Look around the room.");
            CreateAndAnnounce(_run);
        }

        public void Find()
        {
            Stop();
            _mode = Mode.Finding;
            Report(RoomAlignmentStatus.Working, "Looking for the other headset.");
            Discover(_run);
        }

        public void Stop()
        {
            EndSession();
            _alignedTo = null;
            RemoveCreatedAnchor();
            foreach (var anchor in _loaded)
            {
                Remove(anchor);
            }

            _loaded.Clear();
            if (_playSpace != null)
            {
                _playSpace.SetPositionAndRotation(_unalignedPlaySpace.position, _unalignedPlaySpace.rotation);
            }

            Report(RoomAlignmentStatus.Idle, string.Empty);
        }

        private async void CreateAndAnnounce(int run)
        {
            await _sessionStopped;
            if (run != _run)
            {
                return;
            }

            var anchor = Instantiate(_marker, Vector3.zero, Quaternion.identity).AddComponent<OVRSpatialAnchor>();
            _created = anchor;
            var localized = await anchor.WhenLocalizedAsync();
            if (run != _run)
            {
                return;
            }

            if (!localized)
            {
                Fail("Could not create the anchor.");
                return;
            }

            var saved = await anchor.SaveAnchorAsync();
            if (run != _run)
            {
                return;
            }

            if (!saved.Success)
            {
                Fail("Could not save the anchor: " + saved.Status);
                return;
            }

            Report(RoomAlignmentStatus.Working, "Announcing this room.");
            var advertised = await OVRColocationSession.StartAdvertisementAsync(Encoding.UTF8.GetBytes(SessionTag));
            if (run != _run)
            {
                await OVRColocationSession.StopAdvertisementAsync();
                return;
            }

            if (!advertised.TryGetValue(out var group))
            {
                Fail("Could not announce the room: " + advertised.Status);
                return;
            }

            _advertising = true;
            Report(RoomAlignmentStatus.Working, "Sharing the anchor.");
            _anchors.ShareSpatialAnchors(new List<OVRSpatialAnchor> { anchor }, group);
        }

        private void OnShared(List<OVRSpatialAnchor> shared, OVRAnchor.ShareResult result)
        {
            if (_mode != Mode.Sharing || _created == null)
            {
                return;
            }

            if (shared == null)
            {
                Fail("Could not share the anchor: " + result);
                return;
            }

            if (shared.Contains(_created))
            {
                AlignTo(_created, "Shared. Now press Find on the other headset.", _run);
            }
        }

        private async void Discover(int run)
        {
            await _sessionStopped;
            if (run != _run)
            {
                return;
            }

            _discovering = true;
            var started = await OVRColocationSession.StartDiscoveryAsync();
            if (run != _run)
            {
                return;
            }

            if (!started.Success)
            {
                Fail("Could not search for headsets: " + started.Status);
                return;
            }

            await Awaitable.WaitForSecondsAsync(_discoveryTimeoutSeconds);
            if (run == _run && _discovering)
            {
                Fail("No headset found. Is the other one sharing?");
            }
        }

        private void OnFound(OVRColocationSession.Data session)
        {
            if (_mode != Mode.Finding || !_discovering || Encoding.UTF8.GetString(session.Metadata) != SessionTag)
            {
                return;
            }

            EndSession();
            _mode = Mode.Finding;
            _group = session.AdvertisementUuid;
            _attemptsLeft = _loadAttempts;
            Report(RoomAlignmentStatus.Working, "Found it. Loading the anchor.");
            Load();
        }

        private void Load()
        {
            _attemptsLeft--;
            _anchors.LoadAndInstantiateAnchorsFromGroup(_marker, _group);
        }

        private async void OnLoaded(List<OVRSpatialAnchor> loaded, OVRSpatialAnchor.OperationResult result)
        {
            if (_mode != Mode.Finding)
            {
                loaded?.ForEach(Remove);
                return;
            }

            if (loaded != null && loaded.Count > 0)
            {
                _loaded.AddRange(loaded);
                AlignTo(_loaded[0], "Lined up. Both markers should be on the same spot.", _run);
                return;
            }

            if (_attemptsLeft <= 0)
            {
                Fail("Could not load the anchor: " + result);
                return;
            }

            var run = _run;
            await Awaitable.WaitForSecondsAsync(_loadRetrySeconds);
            if (run == _run)
            {
                Load();
            }
        }

        private async void AlignTo(OVRSpatialAnchor anchor, string message, int run)
        {
            var localized = await anchor.WhenLocalizedAsync();
            await Awaitable.NextFrameAsync();
            if (run != _run || anchor == null)
            {
                return;
            }

            if (!localized)
            {
                Fail("Could not locate the anchor in this room.");
                return;
            }

            _alignedTo = anchor;
            MovePlaySpaceOnto(anchor);
            _mode = Mode.None;
            Report(RoomAlignmentStatus.Aligned, message);
        }

        private async void Realign()
        {
            var run = _run;
            await Awaitable.NextFrameAsync();
            if (run != _run || _alignedTo == null)
            {
                return;
            }

            MovePlaySpaceOnto(_alignedTo);
            Report(RoomAlignmentStatus.Aligned, "Lined up again after recentering.");
        }

        private void MovePlaySpaceOnto(OVRSpatialAnchor anchor)
        {
            var pose = RigAlignment.RigPoseFor(
                _playSpace.InverseTransformPoint(anchor.transform.position),
                Quaternion.Inverse(_playSpace.rotation) * anchor.transform.rotation);
            _playSpace.SetPositionAndRotation(pose.position, pose.rotation);
        }

        private void Fail(string reason)
        {
            EndSession();
            RemoveCreatedAnchor();
            Report(RoomAlignmentStatus.Failed, reason);
        }

        private void EndSession()
        {
            _run++;
            _mode = Mode.None;
            if (_discovering)
            {
                _discovering = false;
                _sessionStopped = StopDiscovery();
            }

            if (_advertising)
            {
                _advertising = false;
                _sessionStopped = StopAdvertising();
            }
        }

        private static async Task StopDiscovery() => await OVRColocationSession.StopDiscoveryAsync();

        private static async Task StopAdvertising() => await OVRColocationSession.StopAdvertisementAsync();

        private async void RemoveCreatedAnchor()
        {
            var anchor = _created;
            _created = null;
            if (anchor == null)
            {
                return;
            }

            if (anchor.Created)
            {
                await anchor.EraseAnchorAsync();
            }

            Remove(anchor);
        }

        private static void Remove(OVRSpatialAnchor anchor)
        {
            if (anchor != null)
            {
                Destroy(anchor.gameObject);
            }
        }

        private void Report(RoomAlignmentStatus status, string message) => Changed?.Invoke(status, message);
    }
}
