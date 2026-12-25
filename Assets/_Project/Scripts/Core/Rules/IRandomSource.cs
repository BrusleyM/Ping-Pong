namespace PingPong.Core
{
    public interface IRandomSource
    {
        int NextBelow(int exclusiveUpperBound);
    }
}
