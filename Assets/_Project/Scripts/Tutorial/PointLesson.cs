using PingPong.Core;

namespace PingPong.Tutorial
{
    public static class PointLesson
    {
        public static string Explain(Side localPlayer, Side winner, PointReason reason)
        {
            return winner == localPlayer ? PointWon(reason) : PointLost(reason);
        }

        private static string PointWon(PointReason reason)
        {
            switch (reason)
            {
                case PointReason.ServeMissedOwnSide:
                case PointReason.ServeBouncedTwiceOnOwnSide:
                case PointReason.ServeFault:
                    return "Their serve was faulty: point to you";
                case PointReason.BouncedOnOwnSide:
                    return "Their return bounced on their own side: point to you";
                case PointReason.DoubleBounce:
                    return "They let it bounce twice: point to you";
                case PointReason.DoubleHit:
                    return "They hit it twice in a row: point to you";
                case PointReason.Volley:
                    return "They hit it before it bounced: point to you";
                case PointReason.Long:
                    return "Their ball was long: point to you";
                case PointReason.Out:
                    return "Their ball went out: point to you";
                default:
                    return "They could not return it: point to you";
            }
        }

        private static string PointLost(PointReason reason)
        {
            switch (reason)
            {
                case PointReason.ServeMissedOwnSide:
                    return "A serve must bounce on your side first";
                case PointReason.ServeBouncedTwiceOnOwnSide:
                    return "Your serve bounced twice on your side";
                case PointReason.ServeFault:
                    return "A serve must reach their side";
                case PointReason.BouncedOnOwnSide:
                    return "Your return must land on their side, not yours";
                case PointReason.DoubleBounce:
                    return "It bounced twice on your side: hit it after one bounce";
                case PointReason.DoubleHit:
                    return "You hit it twice in a row";
                case PointReason.Volley:
                    return "You hit it over the table before it bounced: let it bounce first";
                case PointReason.Long:
                    return "Your ball went long";
                case PointReason.Out:
                    return "Your ball went out";
                default:
                    return "You did not return it: hit it back after one bounce";
            }
        }
    }
}
