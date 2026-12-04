using NUnit.Framework;

namespace PingPong.GameFeel.Tests
{
    public sealed class BoardLinesTests
    {
        [Test]
        public void TheStadiumBoardShortensALongNameToKeepTheWordWins()
        {
            Assert.That(BoardLines.Winner("Thabo", 11), Is.EqualTo("Thabo WINS"));
            Assert.That(BoardLines.Winner("Mahlatse", 11), Is.EqualTo("Mahlat WINS"));
        }
    }
}
