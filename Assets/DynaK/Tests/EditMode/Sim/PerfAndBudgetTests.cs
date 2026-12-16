using System;
using System.Diagnostics;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class PerfAndBudgetTests
    {
        /// <summary>Camera-limited worst-case screen density on the ground plane (plan section 2.8).</summary>
        private const double WorstCasePxPerMeter = 200.0;

        // ---- performance ----

        // Circles at 10 m/s with full lateral command and no thrust: radius v^2 / a = ~3.5 m, so the missile stays in the
        // arena and runs the whole 60 s (7200 ticks), crossing about 3 substeps per tick.
        private static Plan CirclePlan()
        {
            return new Plan(new[] { new PlanNode(0, 0, -Fx.ControlOne) });
        }

        private static double BestOfMs(SimState start, Plan plan, SimLevel level, out Trajectory last)
        {
            last = null;
            for (int i = 0; i < 5; i++)
            {
                last = Simulator.Run(start, plan, level);
            }

            double best = double.MaxValue;
            for (int i = 0; i < 20; i++)
            {
                long t0 = Stopwatch.GetTimestamp();
                last = Simulator.Run(start, plan, level);
                best = Math.Min(best, (Stopwatch.GetTimestamp() - t0) * 1000.0 / Stopwatch.Frequency);
            }

            return best;
        }

        [Test]
        [Category("Perf")]
        public void FullTrajectory_InMaze_RunsWellUnderAFrame()
        {
            SimParams p = TestLevels.Params();
            SimLevel level = TestLevels.Dogleg(p);
            var start = SimState.CreateInitial(p, new Fx2(TestLevels.M(15), TestLevels.M(-8)), Bam.FromDegrees(90), TestUtil.SpeedQ(10));

            Trajectory last;
            double best = BestOfMs(start, CirclePlan(), level, out last);

            TestContext.Out.WriteLine("Maze run: {0} ticks, best of 20 = {1:F3} ms ({2})", last.TickCount, best, last.FinalStatus);
            Assert.AreEqual(SimStatus.Timeout, last.FinalStatus, "must run the full length");
            Assert.AreEqual(p.MaxTicks, last.TickCount);

            // Release builds measure around 1-3 ms; the bound is loose so Debug builds and busy CI machines pass.
            Assert.Less(best, 30.0, "Run too slow: " + best + " ms for " + last.TickCount + " ticks");
        }

        [Test]
        [Category("Perf")]
        public void FullTrajectory_OpenField_RunsWellUnderAFrame()
        {
            SimParams p = TestLevels.Params();
            var start = SimState.CreateInitial(p, new Fx2(0, 0), 0, TestUtil.SpeedQ(10));

            Trajectory last;
            double best = BestOfMs(start, CirclePlan(), SimLevel.Open(p), out last);

            TestContext.Out.WriteLine("Open run: {0} ticks, best of 20 = {1:F3} ms ({2})", last.TickCount, best, last.FinalStatus);
            Assert.AreEqual(SimStatus.Timeout, last.FinalStatus);
            Assert.AreEqual(p.MaxTicks, last.TickCount);
            Assert.Less(best, 30.0);
        }

        [Test]
        [Category("Perf")]
        public void BakeLargeLevel_StaysWithinInteractiveTime()
        {
            SimParams p = TestLevels.Params();
            var sw = Stopwatch.StartNew();
            SimLevel level = TestLevels.Dogleg(p);
            sw.Stop();
            TestContext.Out.WriteLine("Bake 60x60 m ({0} cells, {1} blocked): {2} ms", level.Grid.Width * level.Grid.Height, level.Grid.BlockedCount, sw.ElapsedMilliseconds);
            Assert.Less(sw.ElapsedMilliseconds, 2000);
        }

        // ---- continuity budget (analytic checks on the default parameters) ----

        private static double Meters(long units) { return units / 65536.0; }

        [Test]
        public void Budget_TurnPolylineSagittaIsSubPixel()
        {
            SimParams p = SimParams.CreateDefault();
            double dt = 1.0 / p.TicksPerSecond;
            double aLatMax = (p.MaxLateralForce / 65536.0) / (p.DryMass / 1048576.0); // lightest missile turns hardest
            double sagitta = aLatMax * dt * dt / 8.0;
            Assert.LessOrEqual(sagitta, 0.25 / WorstCasePxPerMeter, "sagitta " + sagitta + " m");
        }

        [Test]
        public void Budget_SpeedQuantumIsMuchSmallerThanOneTickOfThrust()
        {
            SimParams p = SimParams.CreateDefault();
            double dvPerTick = (p.MaxThrust / 65536.0) / ((p.DryMass + p.PropellantMass0) / 1048576.0) / p.TicksPerSecond;
            double quantum = 1.0 / (1 << Fx.SpeedShift);
            Assert.Greater(dvPerTick / quantum, 100.0);
        }

        [Test]
        public void Budget_PositionQuantumIsFarFinerThanTheCollisionCell()
        {
            SimParams p = SimParams.CreateDefault();
            Assert.GreaterOrEqual(p.CellSize, 1000);
            Assert.Less(Meters(1), Meters(p.CellSize) / 1000.0);
        }

        [Test]
        public void Budget_CellSizeIsAtMostOneThirdOfMissileRadius()
        {
            SimParams p = SimParams.CreateDefault();
            Assert.LessOrEqual(p.CellSize, (p.MissileRadius + 2) / 3, "cell " + p.CellSize + " radius " + p.MissileRadius);
            Assert.LessOrEqual(Meters(p.CellSize) / 2.0, 0.025 + 1e-4, "impact point precision is half a cell");
        }
    }
}
