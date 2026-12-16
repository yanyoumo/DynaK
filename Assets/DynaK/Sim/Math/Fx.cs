using System;

namespace DynaK.Sim
{
    /// <summary>
    /// Fixed-point conventions and integer arithmetic helpers shared by the whole simulation.
    /// Every division rounds to nearest with ties away from zero (symmetric around 0), unless
    /// the method name says otherwise.
    /// </summary>
    public static class Fx
    {
        /// <summary>Position unit = 1 / 2^16 m.</summary>
        public const int PosShift = 16;

        /// <summary>Speed unit = 1 / 2^12 m/s.</summary>
        public const int SpeedShift = 12;

        /// <summary>Mass and propellant unit = 1 / 2^20 kg.</summary>
        public const int MassShift = 20;

        /// <summary>Force unit = 1 / 2^16 N.</summary>
        public const int ForceShift = 16;

        /// <summary>Control quantisation: throttle is Q0.16 in [0, ControlOne], lateral in [-ControlOne, ControlOne].</summary>
        public const int ControlShift = 16;

        public const int ControlOne = 1 << ControlShift;

        public static int Clamp(int v, int min, int max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        public static long Clamp(long v, long min, long max)
        {
            return v < min ? min : (v > max ? max : v);
        }

        /// <summary>n / d rounded to nearest, ties away from zero. d must not be 0.</summary>
        public static long RoundDiv(long n, long d)
        {
            long q = n / d;
            long r = n % d;
            if (r == 0)
            {
                return q;
            }

            long ar = r < 0 ? -r : r;
            long ad = d < 0 ? -d : d;
            if (ar >= ad - ar)
            {
                q += ((n < 0) != (d < 0)) ? -1 : 1;
            }

            return q;
        }

        /// <summary>floor(n / d) for d &gt; 0 (rounds toward negative infinity, unlike <c>/</c>).</summary>
        public static long FloorDiv(long n, long d)
        {
            long q = n / d;
            return (n % d != 0 && n < 0) ? q - 1 : q;
        }

        /// <summary>ceil(n / d) for n >= 0 and d > 0.</summary>
        public static long CeilDiv(long n, long d)
        {
            return (n + d - 1) / d;
        }

        /// <summary>v / 2^shift rounded to nearest, ties away from zero.</summary>
        public static long RoundShift(long v, int shift)
        {
            if (shift == 0)
            {
                return v;
            }

            long half = 1L << (shift - 1);
            return v >= 0 ? (v + half) >> shift : -((-v + half) >> shift);
        }

        /// <summary>
        /// a * b / c with a full 128-bit intermediate product, rounded to nearest (ties away from zero).
        /// Throws <see cref="OverflowException"/> if the result does not fit in a long.
        /// </summary>
        public static long MulDiv(long a, long b, long c)
        {
            if (c == 0)
            {
                throw new DivideByZeroException();
            }

            bool negative = (a < 0) ^ (b < 0) ^ (c < 0);
            ulong ua = a < 0 ? (ulong)(-a) : (ulong)a;
            ulong ub = b < 0 ? (ulong)(-b) : (ulong)b;
            ulong uc = c < 0 ? (ulong)(-c) : (ulong)c;

            Mul128(ua, ub, out ulong hi, out ulong lo);

            ulong q;
            ulong rem;
            if (hi == 0)
            {
                q = lo / uc;
                rem = lo % uc;
            }
            else
            {
                if (hi >= uc)
                {
                    throw new OverflowException();
                }

                q = DivRem128(hi, lo, uc, out rem);
            }

            if (rem >= uc - rem)
            {
                if (q == ulong.MaxValue)
                {
                    throw new OverflowException();
                }

                q++;
            }

            if (q > (ulong)long.MaxValue)
            {
                throw new OverflowException();
            }

            return negative ? -(long)q : (long)q;
        }

        /// <summary>(hi:lo) / d and remainder, for hi &lt; d (Hacker's Delight divlu, 32-bit digits).</summary>
        private static ulong DivRem128(ulong hi, ulong lo, ulong d, out ulong rem)
        {
            const ulong b = 1UL << 32;
            int s = LeadingZeros(d);
            if (s > 0)
            {
                d <<= s;
                hi = (hi << s) | (lo >> (64 - s));
                lo <<= s;
            }

            ulong dn1 = d >> 32;
            ulong dn0 = d & 0xFFFFFFFFUL;
            ulong un1 = lo >> 32;
            ulong un0 = lo & 0xFFFFFFFFUL;

            ulong q1 = hi / dn1;
            ulong rhat = hi - q1 * dn1;
            while (q1 >= b || q1 * dn0 > ((rhat << 32) | un1))
            {
                q1--;
                rhat += dn1;
                if (rhat >= b)
                {
                    break;
                }
            }

            ulong un21 = (hi << 32) + un1 - q1 * d;
            ulong q0 = un21 / dn1;
            rhat = un21 - q0 * dn1;
            while (q0 >= b || q0 * dn0 > ((rhat << 32) | un0))
            {
                q0--;
                rhat += dn1;
                if (rhat >= b)
                {
                    break;
                }
            }

            rem = ((un21 << 32) + un0 - q0 * d) >> s;
            return (q1 << 32) | q0;
        }

        private static int LeadingZeros(ulong v)
        {
            int n = 0;
            if ((v >> 32) == 0) { n += 32; v <<= 32; }
            if ((v >> 48) == 0) { n += 16; v <<= 16; }
            if ((v >> 56) == 0) { n += 8; v <<= 8; }
            if ((v >> 60) == 0) { n += 4; v <<= 4; }
            if ((v >> 62) == 0) { n += 2; v <<= 2; }
            if ((v >> 63) == 0) { n += 1; }
            return n;
        }

        private static void Mul128(ulong a, ulong b, out ulong hi, out ulong lo)
        {
            const ulong mask = 0xFFFFFFFFUL;
            ulong aL = a & mask, aH = a >> 32;
            ulong bL = b & mask, bH = b >> 32;
            ulong ll = aL * bL;
            ulong lh = aL * bH;
            ulong hl = aH * bL;
            ulong hh = aH * bH;
            ulong mid = (ll >> 32) + (lh & mask) + (hl & mask);
            lo = (ll & mask) | (mid << 32);
            hi = hh + (lh >> 32) + (hl >> 32) + (mid >> 32);
        }

        /// <summary>Authoring / visualisation only. Never feed the result back into simulation state.</summary>
        public static double ToDouble(long q, int shift)
        {
            return q / (double)(1L << shift);
        }

        /// <summary>Authoring / tests only. Rounds to nearest; never call from <see cref="Simulator"/>.</summary>
        public static long FromDouble(double v, int shift)
        {
            return (long)Math.Round(v * (1L << shift), MidpointRounding.AwayFromZero);
        }
    }
}
