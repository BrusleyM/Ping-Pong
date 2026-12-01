using NUnit.Framework;
using PingPong.Core;
using System.Text;

namespace PingPong.Tests
{
    public class RoomListTests
    {
        static RoomAnnouncement Room(string name, string address = "192.168.1.5", ushort port = 7777) => new RoomAnnouncement(name, address, port);

        [Test]
        public void ANewRoomIsAddedAndReportedAsAChange()
        {
            var list = new RoomList(3f);

            Assert.That(list.Hear(Room("Room 1"), 0f), Is.True);
            Assert.That(list.Rooms.Count, Is.EqualTo(1));
        }

        [Test]
        public void HearingTheSameRoomAgainKeepsItAndReportsNoChange()
        {
            var list = new RoomList(3f);
            list.Hear(Room("Room 1"), 0f);

            Assert.That(list.Hear(Room("Room 1"), 1f), Is.False);
            Assert.That(list.Rooms.Count, Is.EqualTo(1));
        }

        [Test]
        public void ARenamedRoomAtTheSameAddressReplacesTheOldName()
        {
            var list = new RoomList(3f);
            list.Hear(Room("Room 1"), 0f);

            Assert.That(list.Hear(Room("Room 2"), 1f), Is.True);
            Assert.That(list.Rooms[0].Name, Is.EqualTo("Room 2"));
        }

        [Test]
        public void ARoomThatStopsAnnouncingIsForgottenAfterTheTimeout()
        {
            var list = new RoomList(3f);
            list.Hear(Room("Room 1"), 0f);
            list.Hear(Room("Room 2", "192.168.1.6"), 2.5f);

            Assert.That(list.Forget(4f), Is.True);

            Assert.That(list.Rooms.Count, Is.EqualTo(1));
            Assert.That(list.Rooms[0].Name, Is.EqualTo("Room 2"));
            Assert.That(list.Forget(4f), Is.False);
        }

        [Test]
        public void ClearingEmptiesTheListAndSaysWhetherAnythingWasThere()
        {
            var list = new RoomList(3f);
            list.Hear(Room("Room 1"), 0f);

            Assert.That(list.Clear(), Is.True);
            Assert.That(list.Clear(), Is.False);
        }

        [Test]
        public void AnAnnouncementSurvivesTheWireWithTheSendersAddress()
        {
            byte[] bytes = RoomWire.Encode("Room 4821", 7777);

            Assert.That(RoomWire.TryDecode(bytes, "192.168.1.57", out RoomAnnouncement room), Is.True);
            Assert.That(room, Is.EqualTo(Room("Room 4821", "192.168.1.57", 7777)));
        }

        [TestCase("")]
        [TestCase("hello")]
        [TestCase("PPM1\n\n7777")]
        [TestCase("PPM1\nRoom\n0")]
        [TestCase("PPM1\nRoom\nnot a port")]
        [TestCase("XXXX\nRoom\n7777")]
        public void MalformedAnnouncementsAreRejected(string text)
        {
            Assert.That(RoomWire.TryDecode(Encoding.UTF8.GetBytes(text), "192.168.1.57", out _), Is.False);
        }

        [Test]
        public void ALongRoomNameIsCutToTheLimit()
        {
            byte[] bytes = RoomWire.Encode(new string('x', 80), 7777);

            RoomWire.TryDecode(bytes, "10.0.0.2", out RoomAnnouncement room);

            Assert.That(room.Name.Length, Is.EqualTo(RoomAnnouncement.MaxNameLength));
        }
    }
}
