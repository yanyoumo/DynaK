namespace DynaK.Sim
{
    /// <summary>
    /// Standard 64-bit FNV-1a over bytes. Multi-byte values are fed little-endian by explicit shifts,
    /// so results never depend on platform endianness.
    /// </summary>
    public static class Fnv64
    {
        public const ulong Offset = 14695981039346656037UL;
        private const ulong Prime = 1099511628211UL;

        public static ulong Mix(ulong h, long v)
        {
            return Mix(h, unchecked((ulong)v));
        }

        public static ulong Mix(ulong h, ulong v)
        {
            unchecked
            {
                for (int i = 0; i < 8; i++)
                {
                    h = (h ^ (v & 0xFFUL)) * Prime;
                    v >>= 8;
                }
            }

            return h;
        }

        public static ulong Mix(ulong h, int v)
        {
            return Mix(h, unchecked((ulong)(long)v));
        }

        public static ulong Mix(ulong h, uint v)
        {
            return Mix(h, (ulong)v);
        }
    }
}
