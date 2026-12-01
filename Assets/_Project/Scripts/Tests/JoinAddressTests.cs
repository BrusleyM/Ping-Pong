using NUnit.Framework;
using PingPong.Core;

namespace PingPong.Tests
{
    public class JoinAddressTests
    {
        [Test]
        public void TheAddressSharesTheNetworkOfTheOwnAddress()
        {
            var join = new JoinAddress("192.168.1.57");

            Assert.That(join.IsAvailable, Is.True);
            Assert.That(join.Address, Does.StartWith("192.168.1."));
        }

        [Test]
        public void SteppingMovesTheLastNumberAndWrapsAroundTheUsableRange()
        {
            var join = new JoinAddress("10.0.0.50");
            join.Step(254 - join.LastOctet);
            Assert.That(join.Address, Is.EqualTo("10.0.0.254"));

            join.Step(1);
            Assert.That(join.Address, Is.EqualTo("10.0.0.1"));

            join.Step(-1);
            Assert.That(join.Address, Is.EqualTo("10.0.0.254"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("not an address")]
        [TestCase("192.168.1.0")]
        [TestCase("192.168.1")]
        public void WithoutAUsableOwnAddressThereIsNothingToJoin(string own)
        {
            var join = new JoinAddress(own);

            Assert.That(join.IsAvailable, Is.False);
            Assert.That(join.Address, Is.Null);
            join.Step(5);
            Assert.That(join.Address, Is.Null);
        }

        [Test]
        public void TheFirstGuessIsTheAddressNextToTheOwnOne()
        {
            Assert.That(new JoinAddress("192.168.1.9").Address, Is.EqualTo("192.168.1.10"));
            Assert.That(new JoinAddress("192.168.1.254").Address, Is.EqualTo("192.168.1.1"));
        }

        [Test]
        public void SteppingNeverLandsOnTheOwnAddress()
        {
            var join = new JoinAddress("192.168.1.5");
            join.Step(3);
            Assert.That(join.Address, Is.EqualTo("192.168.1.9"));
            join.Step(-3);
            Assert.That(join.Address, Is.EqualTo("192.168.1.6"));
            join.Step(-1);
            Assert.That(join.Address, Is.EqualTo("192.168.1.4"), "stepping back from 6 skips the own 5");
        }

        [TestCase("192.168.x.5")]
        [TestCase("999.1.1.5")]
        [TestCase("fe80::1")]
        public void OnlyAWellFormedIPv4OwnAddressCanBeJoinedFrom(string own) => Assert.That(new JoinAddress(own).IsAvailable, Is.False);
    }
}
