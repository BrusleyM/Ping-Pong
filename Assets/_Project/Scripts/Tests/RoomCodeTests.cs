using System;
using NUnit.Framework;
using PingPong.Core;
using PingPong.Presentation;

namespace PingPong.Tests
{
    public sealed class RoomCodeTests
    {
        [Test]
        public void A_new_room_code_is_always_six_digits()
        {
            var random = new Random(7);
            for (var i = 0; i < 200; i++)
            {
                StringAssert.IsMatch("^[0-9]{6}$", RoomCode.New(random));
            }
        }

        [Test]
        public void A_host_reopens_its_own_room_under_the_same_name()
        {
            Assert.AreEqual("483920", RoomNames.ForReopening("483920", true, new Random(1)));
        }

        [Test]
        public void A_guest_who_lost_a_private_room_opens_a_new_private_one()
        {
            var reopened = RoomNames.ForReopening("483920", false, new Random(1));

            Assert.IsTrue(RoomNames.IsPrivate(reopened));
            Assert.AreNotEqual("483920", reopened);
        }

        [Test]
        public void A_guest_who_lost_a_public_room_opens_a_new_public_one()
        {
            var reopened = RoomNames.ForReopening("Room 1234", false, new Random(1));

            Assert.IsFalse(RoomNames.IsPrivate(reopened));
            Assert.AreNotEqual("Room 1234", reopened);
        }

        [Test]
        public void Typing_stops_when_the_code_is_complete()
        {
            var entry = new RoomCodeEntry();
            for (var digit = 1; digit <= 8; digit++)
            {
                entry.Type(digit);
            }

            Assert.IsTrue(entry.IsComplete);
            Assert.AreEqual("123456", entry.Digits);
        }

        [Test]
        public void Erasing_removes_the_last_digit_and_does_nothing_when_empty()
        {
            var entry = new RoomCodeEntry();
            entry.Erase();
            entry.Type(4);
            entry.Type(2);
            entry.Erase();

            Assert.AreEqual("4", entry.Digits);
            Assert.IsFalse(entry.IsComplete);
        }

        [Test]
        public void The_code_slots_show_what_is_still_missing()
        {
            Assert.AreEqual("4 2 _ _ _ _", MenuText.CodeSlots("42"));
        }
    }
}
