namespace PingPong.Core
{
    public sealed class RoomCodeEntry
    {
        public string Digits { get; private set; } = string.Empty;

        public bool IsComplete => Digits.Length == RoomCode.Length;

        public void Type(int digit)
        {
            if (!IsComplete && digit >= 0 && digit <= 9)
            {
                Digits += (char)('0' + digit);
            }
        }

        public void Erase()
        {
            if (Digits.Length > 0)
            {
                Digits = Digits.Substring(0, Digits.Length - 1);
            }
        }

        public void Clear()
        {
            Digits = string.Empty;
        }
    }
}
