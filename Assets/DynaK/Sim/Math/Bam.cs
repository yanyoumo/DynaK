namespace DynaK.Sim
{
    /// <summary>
    /// Binary angle measurement: a uint32 where 2^32 is one full turn. Addition wraps naturally.
    /// Trigonometry is a 4096-entry table with linear interpolation; outputs are Q1.30.
    /// </summary>
    public static class Bam
    {
        public const uint Quarter = 0x40000000u;
        public const uint Half = 0x80000000u;

        /// <summary>Q1.30 value of 1.0.</summary>
        public const int One = 1 << 30;

        /// <summary>round(2^32 / (2 * pi)): BAM units per radian.</summary>
        public const long PerRadian = 683565276L;

        private const int IndexShift = 20;
        private const uint FracMask = (1u << IndexShift) - 1;

        public static int Sin(uint bam)
        {
            int index = (int)(bam >> IndexShift);
            long frac = bam & FracMask;
            int a = SinTable.Values[index];
            int b = SinTable.Values[(index + 1) & (SinTable.Size - 1)];
            return a + (int)Fx.RoundShift((long)(b - a) * frac, IndexShift);
        }

        public static int Cos(uint bam)
        {
            return Sin(unchecked(bam + Quarter));
        }

        /// <summary>Whole degrees to BAM (exact for multiples of 45).</summary>
        public static uint FromDegrees(int degrees)
        {
            long d = ((degrees % 360) + 360) % 360;
            return (uint)((d << 32) / 360);
        }

        /// <summary>Visualisation only.</summary>
        public static double ToRadians(uint bam)
        {
            return bam * (2.0 * System.Math.PI / 4294967296.0);
        }
    }
}
