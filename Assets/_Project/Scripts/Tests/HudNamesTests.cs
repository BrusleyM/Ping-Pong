using NUnit.Framework;
using PingPong.Presentation;

namespace PingPong.Tests
{
    public sealed class HudNamesTests
    {
        [Test]
        public void TheOpponentLabelShowsTheLevelThenTheStyle()
        {
            Assert.That(HudNames.WithStyle("Hard", "Defender"), Is.EqualTo("Hard · Defender"));
        }

        [Test]
        public void ALevelWithoutAStyleKeepsJustTheLevel()
        {
            Assert.That(HudNames.WithStyle("Hard", null), Is.EqualTo("Hard"));
            Assert.That(HudNames.WithStyle("Hard", ""), Is.EqualTo("Hard"));
        }

        [Test]
        public void AMissingLevelStaysMissingSoNoOpponentLabelAppears()
        {
            Assert.That(HudNames.WithStyle(null, "Defender"), Is.Null);
        }
    }
}
