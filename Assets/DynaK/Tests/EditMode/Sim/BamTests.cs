using System;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class BamTests
    {
        [Test]
        public void CardinalAnglesAreExact()
        {
            Assert.AreEqual(0, Bam.Sin(0));
            Assert.AreEqual(Bam.One, Bam.Cos(0));
            Assert.AreEqual(Bam.One, Bam.Sin(Bam.Quarter));
            Assert.AreEqual(0, Bam.Cos(Bam.Quarter));
            Assert.AreEqual(0, Bam.Sin(Bam.Half));
            Assert.AreEqual(-Bam.One, Bam.Cos(Bam.Half));
            Assert.AreEqual(-Bam.One, Bam.Sin(Bam.Half + Bam.Quarter));
            Assert.AreEqual(0, Bam.Cos(Bam.Half + Bam.Quarter));
        }

        [Test]
        public void FromDegrees_ExactForMultiplesOf45()
        {
            Assert.AreEqual(Bam.Quarter, Bam.FromDegrees(90));
            Assert.AreEqual(Bam.Half, Bam.FromDegrees(180));
            Assert.AreEqual(Bam.Half + Bam.Quarter, Bam.FromDegrees(270));
            Assert.AreEqual(Bam.Quarter, Bam.FromDegrees(-270));
            Assert.AreEqual(0u, Bam.FromDegrees(360));
            Assert.AreEqual(Bam.Quarter / 2, Bam.FromDegrees(45));
        }

        [Test]
        public void MatchesMathSinWithinInterpolationError()
        {
            double maxErr = 0;
            for (uint i = 0; i < (1u << 16); i++)
            {
                uint bam = unchecked(i * 65537u);
                double rad = Bam.ToRadians(bam);
                maxErr = Math.Max(maxErr, Math.Abs(Bam.Sin(bam) / (double)Bam.One - Math.Sin(rad)));
                maxErr = Math.Max(maxErr, Math.Abs(Bam.Cos(bam) / (double)Bam.One - Math.Cos(rad)));
            }

            Assert.Less(maxErr, 4e-7);
        }

        [Test]
        public void TableIsOddAndQuarterSymmetric()
        {
            for (uint i = 0; i < 4096; i++)
            {
                uint a = i << 20;
                Assert.AreEqual(-Bam.Sin(a), Bam.Sin(unchecked(0u - a)), "odd symmetry at " + i);
                Assert.AreEqual(Bam.Sin(a), Bam.Sin(unchecked(Bam.Half - a)), "mirror at " + i);
            }
        }

        [Test]
        public void Interpolation_IsMonotonicInFirstQuadrant()
        {
            int prev = Bam.Sin(0);
            for (uint a = 1 << 10; a <= Bam.Quarter; a += 1 << 10)
            {
                int v = Bam.Sin(a);
                Assert.GreaterOrEqual(v, prev);
                prev = v;
            }
        }
    }
}
