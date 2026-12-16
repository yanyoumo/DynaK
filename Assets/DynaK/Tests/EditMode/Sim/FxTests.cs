using System;
using System.Numerics;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class FxTests
    {
        [TestCase(7, 2, 4)]
        [TestCase(-7, 2, -4)]
        [TestCase(7, -2, -4)]
        [TestCase(-7, -2, 4)]
        [TestCase(5, 3, 2)]
        [TestCase(4, 3, 1)]
        [TestCase(-4, 3, -1)]
        [TestCase(6, 3, 2)]
        [TestCase(0, 5, 0)]
        public void RoundDiv_RoundsToNearestTiesAwayFromZero(long n, long d, long expected)
        {
            Assert.AreEqual(expected, Fx.RoundDiv(n, d));
        }

        [TestCase(0, 5, 0)]
        [TestCase(1, 5, 1)]
        [TestCase(5, 5, 1)]
        [TestCase(6, 5, 2)]
        public void CeilDiv_RoundsUp(long n, long d, long expected)
        {
            Assert.AreEqual(expected, Fx.CeilDiv(n, d));
        }

        [TestCase(5, 1, 3)]
        [TestCase(-5, 1, -3)]
        [TestCase(4, 1, 2)]
        [TestCase(1, 1, 1)]
        [TestCase(-1, 1, -1)]
        [TestCase(3, 2, 1)]
        public void RoundShift_MatchesRoundDiv(long v, int shift, long expected)
        {
            Assert.AreEqual(expected, Fx.RoundShift(v, shift));
            Assert.AreEqual(Fx.RoundDiv(v, 1L << shift), Fx.RoundShift(v, shift));
        }

        [Test]
        public void MulDiv_SmallValuesMatchRoundDiv()
        {
            for (long a = -9; a <= 9; a++)
            {
                for (long b = -9; b <= 9; b++)
                {
                    for (long c = -7; c <= 7; c++)
                    {
                        if (c == 0) continue;
                        Assert.AreEqual(Fx.RoundDiv(a * b, c), Fx.MulDiv(a, b, c), a + "*" + b + "/" + c);
                    }
                }
            }
        }

        [Test]
        public void MulDiv_Uses128BitIntermediate()
        {
            // 2^40 * 2^40 would overflow a long, but the quotient is exact.
            long big = 1L << 40;
            Assert.AreEqual(big, Fx.MulDiv(big, big, big));
            Assert.AreEqual(1L << 41, Fx.MulDiv(big, big, 1L << 39));
            Assert.AreEqual(-(1L << 41), Fx.MulDiv(-big, big, 1L << 39));
            Assert.AreEqual(Fx.RoundDiv(long.MaxValue / 3, 2), Fx.MulDiv(long.MaxValue / 3, 1L << 40, 1L << 41));
        }

        [Test]
        public void MulDiv_MatchesBigIntegerReference_OnRandomWideOperands()
        {
            var rng = new Random(2024);
            int compared = 0;
            for (int i = 0; i < 200000; i++)
            {
                int bitsA = rng.Next(1, 63), bitsB = rng.Next(1, 63), bitsC = rng.Next(1, 63);
                long a = RandomBits(rng, bitsA), b = RandomBits(rng, bitsB), c = RandomBits(rng, bitsC);
                if (c == 0)
                {
                    continue;
                }

                BigInteger num = (BigInteger)a * b;
                BigInteger den = c;
                BigInteger absNum = BigInteger.Abs(num), absDen = BigInteger.Abs(den);
                BigInteger q = BigInteger.DivRem(absNum, absDen, out BigInteger r);
                if (r * 2 >= absDen)
                {
                    q += 1;
                }

                if ((num.Sign < 0) != (den.Sign < 0))
                {
                    q = -q;
                }

                if (q > long.MaxValue || q < -long.MaxValue)
                {
                    Assert.Throws<OverflowException>(() => Fx.MulDiv(a, b, c), a + "*" + b + "/" + c);
                }
                else
                {
                    Assert.AreEqual((long)q, Fx.MulDiv(a, b, c), a + "*" + b + "/" + c);
                    compared++;
                }
            }

            Assert.Greater(compared, 50000);
        }

        private static long RandomBits(Random rng, int bits)
        {
            long v = (long)(rng.NextDouble() * Math.Pow(2, bits));
            return rng.Next(0, 2) == 0 ? v : -v;
        }

        [Test]
        public void MulDiv_RoundsTiesAwayFromZeroWith128BitProduct()
        {
            long a = 1L << 61;
            long c = 1L << 62;
            // 9 * 2^61 exceeds 64 bits; exact quotient is 4.5.
            Assert.AreEqual(5L, Fx.MulDiv(a, 9, c));
            Assert.AreEqual(-5L, Fx.MulDiv(-a, 9, c));
            Assert.AreEqual(-5L, Fx.MulDiv(a, 9, -c));
        }

        [Test]
        public void MulDiv_ThrowsOnOverflowAndZeroDivisor()
        {
            Assert.Throws<OverflowException>(() => Fx.MulDiv(long.MaxValue, long.MaxValue, 1));
            Assert.Throws<DivideByZeroException>(() => Fx.MulDiv(1, 1, 0));
        }
    }
}
