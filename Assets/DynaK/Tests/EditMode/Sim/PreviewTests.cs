using System;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class PreviewTests
    {
        private Trajectory DoglegTraj()
        {
            return TestLevels.DoglegWin();
        }

        [Test]
        public void Sampler_AtIntegerTick_MatchesSampleExactly()
        {
            Trajectory t = DoglegTraj();
            for (int i = 0; i < t.Samples.Count; i += Math.Max(1, t.Samples.Count / 20))
            {
                TrajectorySampler.Pose pose = TrajectorySampler.At(t, t.Samples[i].Tick);
                Assert.AreEqual(t.Samples[i].Pos, pose.Pos, "tick " + t.Samples[i].Tick);
                Assert.AreEqual(t.Samples[i].Heading, pose.Heading);
                Assert.AreEqual(t.Samples[i].Speed, pose.Speed);
                Assert.AreEqual(0, pose.FracQ16);
            }
        }

        [Test]
        public void Sampler_Halfway_IsMidpointOfAdjacentSamples()
        {
            Trajectory t = DoglegTraj();
            Assert.Greater(t.Samples.Count, 4);
            TrajectorySample a = t.Samples[10];
            TrajectorySample b = t.Samples[11];
            TrajectorySampler.Pose pose = TrajectorySampler.At(t, a.Tick + 0.5);
            Assert.AreEqual(a.Tick, pose.TickLo);
            Assert.AreEqual(b.Tick, pose.TickHi);
            Assert.AreEqual(Fx.ControlOne / 2, pose.FracQ16);
            Assert.AreEqual(TrajectorySampler.Lerp(a.Pos, b.Pos, Fx.ControlOne / 2), pose.Pos);
            Assert.AreEqual(TrajectorySampler.LerpHeading(a.Heading, b.Heading, Fx.ControlOne / 2), pose.Heading);
        }

        [Test]
        public void Sampler_ClampsOutsideRange()
        {
            Trajectory t = DoglegTraj();
            TrajectorySampler.Pose before = TrajectorySampler.At(t, -10);
            Assert.AreEqual(t.Samples[0].Pos, before.Pos);
            TrajectorySampler.Pose after = TrajectorySampler.At(t, t.Samples[t.Samples.Count - 1].Tick + 100);
            Assert.AreEqual(t.Samples[t.Samples.Count - 1].Pos, after.Pos);
        }

        [Test]
        public void HeadingLerp_UsesShortestArcAcrossWrap()
        {
            uint a = unchecked((uint)(0u - 1000));
            uint b = 1000u;
            uint mid = TrajectorySampler.LerpHeading(a, b, Fx.ControlOne / 2);
            // Midpoint of shortest arc near 0, not halfway around the circle.
            Assert.LessOrEqual(Math.Abs(unchecked((int)mid)), 2000);
        }

        [Test]
        public void Thinning_KeepsEnds_AndRespectsMinDistance()
        {
            Trajectory t = DoglegTraj();
            long minDist = Fx.FromDouble(0.5, Fx.PosShift);
            int[] idx = TrajectoryThinning.Thin(t.Samples, minDist);
            Assert.AreEqual(0, idx[0]);
            Assert.AreEqual(t.Samples.Count - 1, idx[idx.Length - 1]);
            Assert.Less(idx.Length, t.Samples.Count);
            Assert.Greater(idx.Length, 2);

            for (int i = 1; i < idx.Length - 1; i++)
            {
                Fx2 prev = t.Samples[idx[i - 1]].Pos;
                Fx2 cur = t.Samples[idx[i]].Pos;
                long dx = cur.X - prev.X, dy = cur.Y - prev.Y;
                Assert.GreaterOrEqual(dx * dx + dy * dy, minDist * minDist);
            }
        }

        [Test]
        public void Thinning_ZeroMinDist_KeepsEverything()
        {
            Trajectory t = DoglegTraj();
            int[] idx = TrajectoryThinning.Thin(t.Samples, 0);
            Assert.AreEqual(t.Samples.Count, idx.Length);
        }

        [Test]
        public void Thinning_MinDistFromPxPerMeter_IsAboutOnePixel()
        {
            long d = TrajectoryThinning.MinDistFromPxPerMeter(200);
            Assert.AreEqual(Fx.FromDouble(1.0 / 200.0, Fx.PosShift), d);
        }

        [Test]
        public void PlaybackInterpolation_DoesNotChangeTrajectoryHash()
        {
            Trajectory t = DoglegTraj();
            ulong before = t.Hash;
            for (double p = 0; p < t.TickCount; p += 0.37)
            {
                TrajectorySampler.At(t, p);
            }

            Assert.AreEqual(before, t.Hash);
            Assert.AreEqual(before, t.ComputeHash());
        }
    }
}
