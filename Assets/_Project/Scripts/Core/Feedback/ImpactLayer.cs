namespace PingPong.Core
{
    public enum ImpactLayer { Soft, Medium, Hard }

    public static class ImpactLayers
    {
        public static ImpactLayer For(float speed, float mediumFromSpeed, float hardFromSpeed)
        {
            if (speed >= hardFromSpeed) return ImpactLayer.Hard;
            return speed >= mediumFromSpeed ? ImpactLayer.Medium : ImpactLayer.Soft;
        }
    }
}
