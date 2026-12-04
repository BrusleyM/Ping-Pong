namespace PingPong.GameFeel
{
    public static class BoardLines
    {
        const string Wins = " WINS";

        public static string Winner(string name, int characters)
        {
            int room = System.Math.Max(0, characters - Wins.Length);
            return (name.Length <= room ? name : name.Substring(0, room).TrimEnd()) + Wins;
        }
    }
}
