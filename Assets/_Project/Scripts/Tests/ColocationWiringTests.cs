using System.IO;
using NUnit.Framework;

namespace PingPong.Tests
{
    public sealed class ColocationWiringTests
    {
        [TestCase("com.oculus.permission.USE_ANCHOR_API")]
        [TestCase("com.oculus.permission.IMPORT_EXPORT_IOT_MAP_DATA")]
        [TestCase("com.oculus.permission.USE_COLOCATION_DISCOVERY_API")]
        public void TheAndroidManifestAsksForWhatSharingARoomNeeds(string permission)
        {
            Assert.That(File.ReadAllText("Assets/Plugins/Android/AndroidManifest.xml"), Does.Contain(permission));
        }

        [TestCase("sharedAnchorSupport: 1")]
        [TestCase("colocationSessionSupport: 1")]
        public void TheMetaProjectSettingsKeepRoomSharingSwitchedOn(string setting)
        {
            Assert.That(File.ReadAllText("Assets/Oculus/OculusProjectConfig.asset"), Does.Contain(setting));
        }
    }
}
