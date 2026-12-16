using System;
using System.Collections.Generic;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class CollisionSimTests
    {
        private static readonly ControlSample Coast = new ControlSample(0, 0);

        private SimParams _p;

        [SetUp]
        public void SetUp()
        {
            _p = SimParams.CreateDefault();
            _p.BoundsMin = new Fx2(Pos(-40), Pos(-40));
            _p.BoundsMax = new Fx2(Pos(40), Pos(40));
        }

        private static long Pos(double meters)
        {
            return Fx.FromDouble(meters, Fx.PosShift);
        }

        private CollisionGrid Bake(params Segment[] segs)
        {
            return CollisionGrid.Bake(segs, _p.BoundsMin, _p.BoundsMax, _p.CellSize, _p.MissileRadius);
        }

        private static Segment Seg(double ax, double ay, double bx, double by)
        {
            return new Segment(Pos(ax), Pos(ay), Pos(bx), Pos(by));
        }

        private SimLevel Level(CollisionGrid g)
        {
            return new SimLevel(_p, g, new Fx2(Pos(1000), Pos(1000)), 1);
        }

        private static SimState Launch(SimParams p, double x, double y, uint heading, double mps)
        {
            return SimState.CreateInitial(p, new Fx2(Pos(x), Pos(y)), heading, TestUtil.SpeedQ(mps));
        }

        private static SimState Fly(SimLevel level, SimState s, int maxTicks)
        {
            for (int i = 0; i < maxTicks && s.Status == SimStatus.Flying; i++)
            {
                Simulator.Step(ref s, level, Coast);
            }

            return s;
        }

        // ---- thin wall, any speed ----

        [Test]
        public void ThinWall_StopsEverySpeed_AtTheInflatedSurface()
        {
            CollisionGrid g = Bake(Seg(10, -20, 10, 20));
            SimLevel level = Level(g);

            // First blocked column of the dilated wall (missile radius 3 cells -> reach 2 cells).
            long edge = g.OriginX + (g.CellX(Pos(10)) - 2) * g.CellSize;
            long half = _p.CellSize / 2;

            double[] speeds = { 0.5, 5, 20, 100, 400, 1500, 8000 };
            foreach (double v in speeds)
            {
                SimState s = Fly(level, Launch(_p, 0, 0.123, 0, v), 7000);
                Assert.AreEqual(SimStatus.Crashed, s.Status, "v " + v);
                Assert.AreEqual(FailReason.Crashed, s.FailReason, "v " + v);
                Assert.Less(s.Pos.X, edge, "v " + v);
                Assert.GreaterOrEqual(s.Pos.X, edge - half - 1, "impact point within half a cell, v " + v);
            }
        }

        [Test]
        public void ThinWall_NoTunnelingAcrossSubCellOffsets()
        {
            CollisionGrid g = Bake(Seg(10, -20, 10, 20));
            SimLevel level = Level(g);
            long wallRight = Pos(10) + _p.CellSize * 3;

            for (long offset = 0; offset < _p.CellSize; offset += 97)
            {
                foreach (double v in new[] { 30.0, 777.0, 2500.0 })
                {
                    SimState init = SimState.CreateInitial(_p, new Fx2(offset - Pos(2), 0), 0, TestUtil.SpeedQ(v));
                    SimState s = Fly(level, init, 3000);
                    Assert.AreEqual(SimStatus.Crashed, s.Status, "offset " + offset + " v " + v);
                    Assert.Less(s.Pos.X, wallRight);
                }
            }
        }

        [Test]
        public void ClosedBox_ContainsEveryHeadingSpeedAndStartOffset()
        {
            CollisionGrid g = Bake(
                Seg(-8, -6, 8, -6), Seg(8, -6, 8, 6), Seg(8, 6, -8, 6), Seg(-8, 6, -8, -6));
            SimLevel level = Level(g);

            int runs = 0;
            for (int deg = 0; deg < 360; deg += 5)
            {
                foreach (double v in new[] { 4.0, 35.0, 220.0, 1800.0 })
                {
                    for (int k = 0; k < 4; k++)
                    {
                        var init = SimState.CreateInitial(_p, new Fx2(k * 811 - 1200, k * 523 + 77), Bam.FromDegrees(deg), TestUtil.SpeedQ(v));
                        SimState s = Fly(level, init, 4000);
                        Assert.AreEqual(SimStatus.Crashed, s.Status, "deg " + deg + " v " + v + " k " + k);
                        Assert.That(Math.Abs(s.Pos.X), Is.LessThan(Pos(8)), "deg " + deg + " v " + v);
                        Assert.That(Math.Abs(s.Pos.Y), Is.LessThan(Pos(6)), "deg " + deg + " v " + v);
                        runs++;
                    }
                }
            }

            Assert.AreEqual(72 * 4 * 4, runs);
        }

        [Test]
        public void ClosedDiamond_StaircaseWalls_ContainEveryHeadingAndSpeed()
        {
            CollisionGrid g = Bake(
                Seg(0, -9, 9, 0), Seg(9, 0, 0, 9), Seg(0, 9, -9, 0), Seg(-9, 0, 0, -9));
            SimLevel level = Level(g);

            for (int deg = 0; deg < 360; deg += 3)
            {
                foreach (double v in new[] { 6.0, 60.0, 900.0 })
                {
                    SimState s = Fly(level, Launch(_p, 0.3, -0.2, Bam.FromDegrees(deg), v), 4000);
                    Assert.AreEqual(SimStatus.Crashed, s.Status, "deg " + deg + " v " + v);
                    Assert.That(Math.Abs(s.Pos.X) + Math.Abs(s.Pos.Y), Is.LessThan(Pos(9)), "deg " + deg + " v " + v);
                }
            }
        }

        // ---- corners and grazing ----

        [Test]
        public void InnerCorner_HeadOnAtAnySpeed_StopsInsideTheCorner()
        {
            CollisionGrid g = Bake(Seg(10, -20, 10, 20), Seg(-20, 10, 20, 10));
            SimLevel level = Level(g);
            foreach (double v in new[] { 3.0, 50.0, 1200.0 })
            {
                SimState s = Fly(level, Launch(_p, 0, 0, Bam.FromDegrees(45), v), 3000);
                Assert.AreEqual(SimStatus.Crashed, s.Status, "v " + v);
                Assert.Less(s.Pos.X, Pos(10), "v " + v);
                Assert.Less(s.Pos.Y, Pos(10), "v " + v);
            }
        }

        [Test]
        public void OuterCorner_Graze_PassesWhenCentreClearsTheInflatedCell()
        {
            // Wall along +x from x = 10 at y = 0; missile flies in +y past its end.
            CollisionGrid g = Bake(Seg(10, -30, 10, 0));
            SimLevel level = Level(g);
            long tip = g.OriginX + g.CellX(Pos(10)) * g.CellSize; // left edge of the wall's column
            long reachLeft = tip - 2 * g.CellSize;
            long reachRight = tip + 3 * g.CellSize - 1;

            // Fly +y at x just left of the inflated column: free all the way past the wall tip.
            SimState clear = Fly(level, SimState.CreateInitial(_p, new Fx2(reachLeft - 1, Pos(-20)), Bam.FromDegrees(90), TestUtil.SpeedQ(300)), 3000);
            Assert.AreEqual(SimStatus.OutOfBounds, clear.Status);

            // One position unit further right is inside the inflated column and must crash.
            SimState hit = Fly(level, SimState.CreateInitial(_p, new Fx2(reachLeft, Pos(-20)), Bam.FromDegrees(90), TestUtil.SpeedQ(300)), 3000);
            Assert.AreEqual(SimStatus.Crashed, hit.Status);
            Assert.Less(hit.Pos.Y, Pos(-0.0) + 1);

            // Just right of the inflated column also clears; one unit left of its right edge crashes.
            SimState clearR = Fly(level, SimState.CreateInitial(_p, new Fx2(reachRight + 1, Pos(-20)), Bam.FromDegrees(90), TestUtil.SpeedQ(300)), 3000);
            Assert.AreEqual(SimStatus.OutOfBounds, clearR.Status);
            SimState hitR = Fly(level, SimState.CreateInitial(_p, new Fx2(reachRight, Pos(-20)), Bam.FromDegrees(90), TestUtil.SpeedQ(300)), 3000);
            Assert.AreEqual(SimStatus.Crashed, hitR.Status);
        }

        [Test]
        public void ParallelGraze_FreeRowPassesBlockedRowCrashes()
        {
            CollisionGrid g = Bake(Seg(-30, 5, 30, 5));
            SimLevel level = Level(g);
            long bottomEdge = g.OriginY + (g.CellY(Pos(5)) - 2) * g.CellSize;

            SimState free = Fly(level, SimState.CreateInitial(_p, new Fx2(Pos(-30), bottomEdge - 1), 0, TestUtil.SpeedQ(500)), 3000);
            Assert.AreEqual(SimStatus.OutOfBounds, free.Status);
            Assert.AreEqual(bottomEdge - 1, free.Pos.Y);

            SimState blocked = Fly(level, SimState.CreateInitial(_p, new Fx2(Pos(-30), bottomEdge), 0, TestUtil.SpeedQ(500)), 3000);
            Assert.AreEqual(SimStatus.Crashed, blocked.Status);
        }

        [Test]
        public void Crash_RollsBackToLastFreeSubstep_AndKeepsSpeed()
        {
            CollisionGrid g = Bake(Seg(10, -20, 10, 20));
            SimLevel level = Level(g);
            SimState s = Fly(level, Launch(_p, 0, 0, 0, 100), 100);
            Assert.IsFalse(g.IsBlocked(s.Pos.X, s.Pos.Y));
            Assert.AreEqual(TestUtil.SpeedQ(100), s.Speed);
            Assert.AreEqual(0, s.ImpactSpeed);
        }

        // ---- target ----

        [Test]
        public void TargetHit_FastEnoughIsAWin_AtImpactSpeed()
        {
            var level = SimLevel.WithTarget(_p, new Fx2(Pos(10), 0), Pos(0.5));
            Trajectory t = Simulator.Run(Launch(_p, 0, 0, 0, 20), Plan.Empty, level);
            Assert.AreEqual(SimStatus.Hit, t.FinalStatus);
            Assert.AreEqual(FailReason.None, t.FailReason);
            Assert.IsTrue(t.IsWin);
            Assert.AreEqual(TestUtil.SpeedQ(20), t.ImpactSpeed);
            long dx = t.FinalState.Pos.X - Pos(10);
            Assert.LessOrEqual(dx * dx + t.FinalState.Pos.Y * t.FinalState.Pos.Y, Pos(0.5) * Pos(0.5));
            Assert.Less(t.FinalState.Pos.X, Pos(9.5) + _p.CellSize, "stops at the first substep inside the circle");
        }

        [Test]
        public void TargetHit_TooSlow_IsAFailure()
        {
            var level = SimLevel.WithTarget(_p, new Fx2(Pos(10), 0), Pos(0.5));
            Trajectory t = Simulator.Run(Launch(_p, 0, 0, 0, 3), Plan.Empty, level);
            Assert.AreEqual(SimStatus.Hit, t.FinalStatus);
            Assert.AreEqual(FailReason.HitTooSlow, t.FailReason);
            Assert.IsFalse(t.IsWin);
            Assert.AreEqual(TestUtil.SpeedQ(3), t.ImpactSpeed);
        }

        [Test]
        public void MinImpactSpeed_IsInclusive()
        {
            var level = SimLevel.WithTarget(_p, new Fx2(Pos(10), 0), Pos(0.5));
            SimState atMin = SimState.CreateInitial(_p, new Fx2(0, 0), 0, _p.MinImpactSpeed);
            SimState below = SimState.CreateInitial(_p, new Fx2(0, 0), 0, _p.MinImpactSpeed - 1);
            Trajectory win = Simulator.Run(atMin, Plan.Empty, level);
            Trajectory lose = Simulator.Run(below, Plan.Empty, level);
            Assert.IsTrue(win.IsWin);
            Assert.AreEqual(FailReason.HitTooSlow, lose.FailReason);
        }

        [Test]
        public void ThrustDuringTheHittingTick_CountsTowardImpactSpeed()
        {
            var level = SimLevel.WithTarget(_p, new Fx2(Pos(0.2), 0), Pos(0.1));
            var full = new Plan(new[] { new PlanNode(0, Fx.ControlOne, 0) });
            SimState init = SimState.CreateInitial(_p, new Fx2(0, 0), 0, _p.MinImpactSpeed - 100);
            Trajectory t = Simulator.Run(init, full, level);
            Assert.AreEqual(SimStatus.Hit, t.FinalStatus);
            Assert.Greater(t.ImpactSpeed, _p.MinImpactSpeed - 100);
            Assert.AreEqual(t.FinalState.Speed, t.ImpactSpeed);
        }

        [Test]
        public void TargetIsNotSkipped_ByAFastMissileCrossingItInOneTick()
        {
            var level = SimLevel.WithTarget(_p, new Fx2(Pos(10), 0), Pos(0.25));
            foreach (double v in new[] { 200.0, 900.0, 4000.0 })
            {
                SimState s = Fly(level, Launch(_p, 0, 0.1, 0, v), 100);
                Assert.AreEqual(SimStatus.Hit, s.Status, "v " + v);
                Assert.AreEqual(TestUtil.SpeedQ(v), s.ImpactSpeed);
            }
        }

        [Test]
        public void MissingTheTarget_ContinuesPastIt()
        {
            var level = SimLevel.WithTarget(_p, new Fx2(Pos(10), Pos(3)), Pos(0.5));
            SimState s = Fly(level, Launch(_p, 0, 0, 0, 30), 1000);
            Assert.AreEqual(SimStatus.OutOfBounds, s.Status);
        }

        // ---- priority ----

        [Test]
        public void Priority_WallBeatsTarget()
        {
            CollisionGrid g = Bake(Seg(-5, -5, 5, -5), Seg(5, -5, 5, 5), Seg(5, 5, -5, 5), Seg(-5, 5, -5, -5));
            var covering = new SimLevel(_p, g, new Fx2(Pos(5), 0), Pos(3));

            // Missile already stationary inside blocked cells and inside the target: wall wins.
            SimState inside = SimState.CreateInitial(_p, new Fx2(Pos(5), 0), 0, 0);
            Assert.IsTrue(g.IsBlocked(inside.Pos.X, inside.Pos.Y));
            Simulator.Step(ref inside, covering, Coast);
            Assert.AreEqual(SimStatus.Crashed, inside.Status);
            Assert.AreEqual(1, inside.Tick);
        }

        [Test]
        public void Priority_TargetBeatsOutOfBounds()
        {
            // Every position at or beyond x = BoundsMax.X + 1 is both out of bounds and inside the target circle.
            long bound = Pos(10);
            _p.BoundsMax = new Fx2(bound, Pos(40));
            long radius = Pos(0.5);
            var level = SimLevel.WithTarget(_p, new Fx2(bound + 1 + radius, 0), radius);
            foreach (double v in new[] { 7.0, 40.0, 333.0 })
            {
                for (long off = 0; off < 2000; off += 211)
                {
                    SimState s = Fly(level, SimState.CreateInitial(_p, new Fx2(-Pos(3) + off, 0), 0, TestUtil.SpeedQ(v)), 3000);
                    Assert.AreEqual(SimStatus.Hit, s.Status, "v " + v + " off " + off);
                    Assert.Greater(s.Pos.X, bound);
                }
            }
        }

        [Test]
        public void Priority_WallBeatsOutOfBounds()
        {
            // Every position at or beyond x = BoundsMax.X + 1 is both out of bounds and in a blocked column.
            CollisionGrid probe = CollisionGrid.Bake(new[] { Seg(10.5, -20, 10.5, 20) }, _p.BoundsMin, _p.BoundsMax, _p.CellSize, _p.MissileRadius);
            long edge = probe.OriginX + (probe.CellX(Pos(10.5)) - 2) * probe.CellSize;
            _p.BoundsMax = new Fx2(edge - 1, Pos(40));
            var level = new SimLevel(_p, probe, new Fx2(Pos(1000), Pos(1000)), 1);
            foreach (double v in new[] { 7.0, 40.0, 333.0 })
            {
                for (long off = 0; off < 2000; off += 211)
                {
                    SimState s = Fly(level, SimState.CreateInitial(_p, new Fx2(-Pos(3) + off, 0), 0, TestUtil.SpeedQ(v)), 3000);
                    Assert.AreEqual(SimStatus.Crashed, s.Status, "v " + v + " off " + off);
                    Assert.LessOrEqual(s.Pos.X, edge - 1);
                }
            }
        }

        [Test]
        public void Priority_CrashOnTheLastTickBeatsTimeout()
        {
            CollisionGrid g = Bake(Seg(10, -20, 10, 20));
            _p.MaxTicks = 1;
            var level = new SimLevel(_p, g, new Fx2(Pos(1000), Pos(1000)), 1);
            SimState s = SimState.CreateInitial(_p, new Fx2(Pos(9.8), 0), 0, TestUtil.SpeedQ(50));
            Simulator.Step(ref s, level, Coast);
            Assert.AreEqual(SimStatus.Crashed, s.Status);
            Assert.AreEqual(FailReason.Crashed, s.FailReason);
        }

        // ---- fail reasons ----

        [Test]
        public void FailReasons_AreRecorded()
        {
            SimLevel open = SimLevel.Open(_p);
            Trajectory oob = Simulator.Run(Launch(_p, 0, 0, 0, 50), Plan.Empty, open);
            Assert.AreEqual(SimStatus.OutOfBounds, oob.FinalStatus);
            Assert.AreEqual(FailReason.OutOfBounds, oob.FailReason);
            Assert.IsFalse(oob.IsWin);

            SimParams slow = _p.Clone();
            slow.MaxTicks = 50;
            Trajectory timeout = Simulator.Run(Launch(slow, 0, 0, 0, 1), Plan.Empty, SimLevel.Open(slow));
            Assert.AreEqual(SimStatus.Timeout, timeout.FinalStatus);
            Assert.AreEqual(FailReason.Timeout, timeout.FailReason);
            Assert.AreEqual(50, timeout.TickCount);

            CollisionGrid g = Bake(Seg(10, -20, 10, 20));
            Trajectory crash = Simulator.Run(Launch(_p, 0, 0, 0, 50), Plan.Empty, Level(g));
            Assert.AreEqual(FailReason.Crashed, crash.FailReason);
            Assert.AreEqual(0, crash.ImpactSpeed);
        }

        [Test]
        public void OpenFieldRun_RemainsEquivalentToTheMilestoneOneEntry()
        {
            var plan = new Plan(new[] { new PlanNode(0, Fx.ControlOne, 20000), new PlanNode(200, 0, -30000) });
            SimParams p = _p.Clone();
            p.MaxTicks = 400;
            SimState init = TestUtil.StartAt(p, Bam.FromDegrees(20));
            Trajectory a = Simulator.Run(init, plan, p);
            Trajectory b = Simulator.Run(init, plan, SimLevel.Open(p));
            Assert.AreEqual(a.Hash, b.Hash);
        }

        // ---- full run through a maze ----

        [Test]
        public void Run_FliesAroundAWall_AndWinsAtTheTarget()
        {
            Trajectory t = TestLevels.DoglegWin();
            Assert.IsTrue(t.IsWin, t.FinalStatus + " " + t.FailReason);
            Assert.GreaterOrEqual(t.ImpactSpeed, TestLevels.Params().MinImpactSpeed);
        }
    }
}
