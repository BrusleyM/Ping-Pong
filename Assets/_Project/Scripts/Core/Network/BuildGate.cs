using System;
using System.Text;

namespace PingPong.Core
{
    public static class BuildGate
    {
        public static byte[] Pass(string build) => Encoding.UTF8.GetBytes(build);

        public static bool Matches(string mine, string theirs) => mine == theirs;

        public static bool Admits(string hostBuild, byte[] pass) => pass != null && Matches(hostBuild, Encoding.UTF8.GetString(pass));
    }
}
