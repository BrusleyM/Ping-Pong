namespace PingPong.Core
{
    public enum TableSurface { PlayingSurface, Edge, Underside }

    public static class TableSurfaces
    {
        public const float MinPlayingSurfaceNormalY = 0.5f; // steeper contacts are the table edge, not the surface

        public static TableSurface Of(float contactNormalY)
        {
            if (contactNormalY >= MinPlayingSurfaceNormalY) return TableSurface.PlayingSurface;
            return contactNormalY <= -MinPlayingSurfaceNormalY ? TableSurface.Underside : TableSurface.Edge;
        }
    }
}
