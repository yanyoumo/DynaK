using System;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class SimulatorTests
    {
        private const int One = Fx.ControlOne;
        private static readonly ControlSample Full = new ControlSample(One, 0);
        private static readonly ControlSample Coast = new ControlSample(0, 0);

        private SimParams _p;

        [SetUp]
        public void SetUp()
        {
            _p = SimParams.CreateDefault();
            _p.BoundsMin = new Fx2(-5000L << 16, -5000L << 16);
            _p.BoundsMax = new Fx2(5000L << 16, 5000L << 16);
        }

        // ---- thrust ----

        [Test]
        public void FirstTickOfFullThrust_MatchesRuleExactly()
        {
            SimState s = TestUtil.StartAt(_p);
            Simulator.Step(ref s, _p, Full);

            // dv = u * T / (m * tps): 25 N / (1.4 kg * 120) in 1/4096 m/s units.
            double expected = 25.0 / (1.4 * 120.0) * 4096.0;
            Assert.That(s.Speed, Is.EqualTo(expected).Within(1.0));
            Assert.AreEqual(1, s.Tick);
            Assert.AreEqual(0u, s.Heading);
            Assert.AreEqual(0L, s.Pos.Y);
            Assert.Greater(s.Pos.X, 0L);

            // burn = ceil(0.08 kg/s / 120) in 1/2^20 kg units.
            Assert.AreEqual(_p.PropellantMass0 - 700, s.Propellant);
        }

        [Test]
        public void StraightLine_AcceleratesMonotonicallyAndMatchesRocketEquation()
        {
            SimState s = TestUtil.StartAt(_p);
            long prev = 0;
            for (int i = 0; i < 120; i++)
            {
                Simulator.Step(ref s, _p, Full);
                Assert.Greater(s.Speed, prev, "tick " + i);
                prev = s.Speed;
                Assert.AreEqual(0L, s.Pos.Y);
                Assert.AreEqual(0u, s.Heading);
            }

            // v = (T / mdot) * ln(m0 / m1) with m0 = 1.4 kg, m1 = 1.32 kg.
            double expected = 25.0 / 0.08 * Math.Log(1.4 / 1.32);
            Assert.That(TestUtil.Mps(s.Speed), Is.EqualTo(expected).Within(expected * 0.005));

            // x = integral of v; distance must lie between 0 and v_final * 1 s.
            Assert.That(TestUtil.Meters(s.Pos.X), Is.InRange(0.0, TestUtil.Mps(s.Speed)));
        }

        [Test]
        public void ThrustFollowsHeading()
        {
            SimState up = TestUtil.StartAt(_p, Bam.FromDegrees(90));
            TestUtil.Steps(ref up, _p, Full, 60);
            Assert.AreEqual(0L, up.Pos.X);
            Assert.Greater(up.Pos.Y, 0L);

            SimState left = TestUtil.StartAt(_p, Bam.FromDegrees(180));
            TestUtil.Steps(ref left, _p, Full, 60);
            Assert.AreEqual(0L, left.Pos.Y);
            Assert.Less(left.Pos.X, 0L);
            Assert.AreEqual(up.Speed, left.Speed);
        }

        [Test]
        public void ZeroThrottle_CoastsAtConstantSpeedWithoutBurning()
        {
            long v0 = TestUtil.SpeedQ(12);
            SimState s = TestUtil.StartAt(_p, 0, v0);
            TestUtil.Steps(ref s, _p, Coast, 240);
            Assert.AreEqual(v0, s.Speed);
            Assert.AreEqual(_p.PropellantMass0, s.Propellant);
            Assert.That(TestUtil.Meters(s.Pos.X), Is.EqualTo(24.0).Within(0.01));
        }

        [Test]
        public void ThrottleAboveRangeIsClamped()
        {
            SimState a = TestUtil.StartAt(_p);
            SimState b = TestUtil.StartAt(_p);
            TestUtil.Steps(ref a, _p, Full, 30);
            TestUtil.Steps(ref b, _p, new ControlSample(One * 5, 0), 30);
            Assert.AreEqual(a.Speed, b.Speed);
            Assert.AreEqual(a.Propellant, b.Propellant);

            SimState c = TestUtil.StartAt(_p);
            Simulator.Step(ref c, _p, new ControlSample(-One, 0));
            Assert.AreEqual(0L, c.Speed);
            Assert.AreEqual(_p.PropellantMass0, c.Propellant);
        }

        // ---- fuel ----

        [Test]
        public void HalfThrottle_BurnsHalfAndThrustsHalf()
        {
            SimState full = TestUtil.StartAt(_p);
            SimState half = TestUtil.StartAt(_p);
            Simulator.Step(ref full, _p, Full);
            Simulator.Step(ref half, _p, new ControlSample(One / 2, 0));
            Assert.AreEqual(_p.PropellantMass0 - 350, half.Propellant);
            Assert.That(half.Speed, Is.EqualTo(full.Speed / 2.0).Within(1.0));
        }

        [Test]
        public void SmallestThrottleQuantum_StillConsumesFuel()
        {
            SimState s = TestUtil.StartAt(_p);
            Simulator.Step(ref s, _p, new ControlSample(1, 0));
            Assert.AreEqual(_p.PropellantMass0 - 1, s.Propellant);
        }

        [Test]
        public void ThrustImpulse_IsMonotonicInThrottle()
        {
            long prev = -1;
            for (int u = 0; u <= One; u += 257)
            {
                SimState s = TestUtil.StartAt(_p);
                Simulator.Step(ref s, _p, new ControlSample(u, 0));
                Assert.GreaterOrEqual(s.Speed, prev, "u=" + u);
                prev = s.Speed;
            }
        }

        [Test]
        public void FullThrottle_EmptiesTankAtExpectedTickAndTruncatesLastBurn()
        {
            SimState s = TestUtil.StartAt(_p);
            int emptyTick = -1;
            long lastDv = 0;
            long fullDv = 0;
            long mass600 = 0;
            for (int i = 0; i < 700 && emptyTick < 0; i++)
            {
                long before = s.Speed;
                long massBefore = _p.DryMass + s.Propellant;
                long propBefore = s.Propellant;
                Simulator.Step(ref s, _p, Full);
                Assert.GreaterOrEqual(s.Propellant, 0);
                if (i == 0)
                {
                    fullDv = s.Speed - before;
                }

                if (s.Propellant == 0)
                {
                    emptyTick = s.Tick;
                    lastDv = s.Speed - before;
                    mass600 = massBefore;
                    Assert.Less(propBefore, 700);
                }
            }

            // 419430 units / 700 per tick = 599.18 -> 599 full ticks then a 130-unit remainder on tick 600.
            Assert.AreEqual(600, emptyTick);

            // Last tick delivered 130/700 of a full-throttle impulse at the then-lighter mass.
            double expected = 25.0 / (TestUtil.Kg(mass600) * 120.0) * (130.0 / 700.0) * 4096.0;
            Assert.That(lastDv, Is.EqualTo(expected).Within(1.0));
            Assert.Less(lastDv, fullDv);
            Assert.Greater(lastDv, 0L);
        }

        [Test]
        public void AfterFuelEmpty_ThrottleDoesNothingButSpeedIsKept()
        {
            SimState s = TestUtil.StartAt(_p);
            TestUtil.Steps(ref s, _p, Full, 600);
            Assert.AreEqual(0, s.Propellant);

            // Total delta-v of the whole tank: (T/mdot) * ln(1.4/1.0).
            double ideal = 25.0 / 0.08 * Math.Log(1.4);
            Assert.That(TestUtil.Mps(s.Speed), Is.EqualTo(ideal).Within(ideal * 0.005));

            long v = s.Speed;
            Fx2 pos = s.Pos;
            TestUtil.Steps(ref s, _p, Full, 120);
            Assert.AreEqual(v, s.Speed);
            Assert.AreEqual(0, s.Propellant);
            Assert.Greater(s.Pos.X, pos.X);
            Assert.AreEqual(720, s.Tick);
        }

        [Test]
        public void MassDropsAsFuelBurns_SoAccelerationRises()
        {
            SimState s = TestUtil.StartAt(_p);
            Simulator.Step(ref s, _p, Full);
            long firstDv = s.Speed;
            TestUtil.Steps(ref s, _p, Full, 400);
            long before = s.Speed;
            Simulator.Step(ref s, _p, Full);
            Assert.Greater(s.Speed - before, firstDv);
        }

        // ---- lateral ----

        [TestCase(-One)]
        [TestCase(-12345)]
        [TestCase(1)]
        [TestCase(One / 2)]
        [TestCase(One)]
        public void Lateral_NeverChangesSpeedOrPropellant(int lateral)
        {
            long v0 = TestUtil.SpeedQ(10);
            SimState s = TestUtil.StartAt(_p, 0, v0);
            for (int i = 0; i < 600; i++)
            {
                Simulator.Step(ref s, _p, new ControlSample(0, lateral));
                Assert.AreEqual(v0, s.Speed, "tick " + i);
                Assert.AreEqual(_p.PropellantMass0, s.Propellant);
            }
        }

        [Test]
        public void Lateral_DoesNotAffectThrustOrFuelHistory()
        {
            SimState straight = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(3));
            SimState turning = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(3));
            for (int i = 0; i < 700; i++)
            {
                int u = (i * 977) % (One + 1);
                int l = ((i * 4093) % (2 * One + 1)) - One;
                Simulator.Step(ref straight, _p, new ControlSample(u, 0));
                Simulator.Step(ref turning, _p, new ControlSample(u, l));
                Assert.AreEqual(straight.Speed, turning.Speed, "speed at tick " + i);
                Assert.AreEqual(straight.Propellant, turning.Propellant, "propellant at tick " + i);
            }
        }

        [Test]
        public void Lateral_TurnRateMatchesLateralAccelerationOverSpeed()
        {
            SimState s = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(10));
            TestUtil.Steps(ref s, _p, new ControlSample(0, One), 120);

            // omega = (40 N / 1.4 kg) / 10 m/s = 2.857 rad/s, one second.
            double expected = 40.0 / 1.4 / 10.0;
            Assert.That(Bam.ToRadians(s.Heading), Is.EqualTo(expected).Within(0.001));
        }

        [Test]
        public void Lateral_FullCircleReturnsNearStart()
        {
            SimState s = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(10));
            // Circle period = 2*pi*v / a = 2*pi*10 / 28.571 = 2.199 s ~ 263.9 ticks.
            TestUtil.Steps(ref s, _p, new ControlSample(0, One), 264);
            Assert.That(Bam.ToRadians(s.Heading), Is.LessThan(0.05).Or.GreaterThan(2 * Math.PI - 0.05));
            Assert.That(TestUtil.Meters(s.Pos.X), Is.EqualTo(0.0).Within(0.2));
            Assert.That(TestUtil.Meters(s.Pos.Y), Is.EqualTo(0.0).Within(0.2));
        }

        [Test]
        public void Lateral_SignConventionAndExactSymmetry()
        {
            SimState left = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(10));
            SimState right = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(10));
            Simulator.Step(ref left, _p, new ControlSample(0, One));
            Simulator.Step(ref right, _p, new ControlSample(0, -One));
            Assert.That(left.Heading, Is.GreaterThan(0u).And.LessThan(Bam.Half));
            Assert.That(right.Heading, Is.GreaterThan(Bam.Half));
            Assert.AreEqual(unchecked(0u - left.Heading), right.Heading);
            Assert.AreEqual(left.Pos.Y, -right.Pos.Y);
            Assert.AreEqual(left.Pos.X, right.Pos.X);
        }

        [Test]
        public void Lateral_TurnsSlowerWhenHeavier()
        {
            SimParams light = _p.Clone();
            SimParams heavy = _p.Clone();
            heavy.DryMass = 4L << 20;
            SimState a = TestUtil.StartAt(light, 0, TestUtil.SpeedQ(10));
            SimState b = TestUtil.StartAt(heavy, 0, TestUtil.SpeedQ(10));
            Simulator.Step(ref a, light, new ControlSample(0, One));
            Simulator.Step(ref b, heavy, new ControlSample(0, One));
            Assert.Greater(a.Heading, b.Heading);
        }

        [Test]
        public void Lateral_TurnsFasterAsFuelBurnsOff()
        {
            SimState full = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(10));
            SimState empty = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(10));
            empty.Propellant = 0;
            Simulator.Step(ref full, _p, new ControlSample(0, One));
            Simulator.Step(ref empty, _p, new ControlSample(0, One));
            Assert.Greater(empty.Heading, full.Heading);
        }

        // ---- speed floor and wraparound ----

        [Test]
        public void ZeroSpeed_TurnsAtFloorRateWithoutMoving()
        {
            SimState s = TestUtil.StartAt(_p);
            TestUtil.Steps(ref s, _p, new ControlSample(0, One), 60);
            Assert.AreEqual(0L, s.Speed);
            Assert.AreEqual(new Fx2(0, 0), s.Pos);

            // (40 / 1.4) / (2 m/s) = 14.29 rad/s -> 0.119 rad per tick.
            double perTick = 40.0 / 1.4 / 2.0 / 120.0;
            Assert.That(Bam.ToRadians(s.Heading), Is.EqualTo((perTick * 60) % (2 * Math.PI)).Within(0.002));
        }

        [Test]
        public void BelowFloor_BehavesLikeFloor_AboveFloorIsInverselyProportional()
        {
            uint HeadingAfterOneTick(double mps)
            {
                SimState s = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(mps));
                Simulator.Step(ref s, _p, new ControlSample(0, One));
                return s.Heading;
            }

            uint atZero = HeadingAfterOneTick(0);
            Assert.AreEqual(atZero, HeadingAfterOneTick(1.0));
            Assert.AreEqual(atZero, HeadingAfterOneTick(2.0));
            Assert.That((double)HeadingAfterOneTick(4.0), Is.EqualTo(atZero / 2.0).Within(2.0));
            Assert.That((double)HeadingAfterOneTick(8.0), Is.EqualTo(atZero / 4.0).Within(2.0));
        }

        [Test]
        public void Heading_WrapsModuloOneTurn()
        {
            SimState up = TestUtil.StartAt(_p, 0xFFFFFFF0u, TestUtil.SpeedQ(10));
            Simulator.Step(ref up, _p, new ControlSample(0, One));
            Assert.Less(up.Heading, 0x10000000u);
            Assert.Greater(up.Heading, 0u);

            SimState down = TestUtil.StartAt(_p, 16u, TestUtil.SpeedQ(10));
            Simulator.Step(ref down, _p, new ControlSample(0, -One));
            Assert.Greater(down.Heading, 0xF0000000u);
        }

        [Test]
        public void Heading_SeveralTurnsKeepsTheSameStateAsOneTurnApart()
        {
            // Two full turns of lateral command: heading advances by exactly the sum of per-tick increments mod 2^32.
            SimState s = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(10));
            ulong total = 0;
            for (int i = 0; i < 600; i++)
            {
                uint before = s.Heading;
                Simulator.Step(ref s, _p, new ControlSample(0, One));
                total += unchecked(s.Heading - before);
            }

            Assert.AreEqual((uint)(total & 0xFFFFFFFFUL), s.Heading);
            Assert.Greater(total, 1UL << 32);
        }

        // ---- status, determinism ----

        [Test]
        public void Timeout_StopsAtMaxTicks()
        {
            _p.MaxTicks = 10;
            SimState s = TestUtil.StartAt(_p);
            TestUtil.Steps(ref s, _p, Coast, 9);
            Assert.AreEqual(SimStatus.Flying, s.Status);
            Simulator.Step(ref s, _p, Coast);
            Assert.AreEqual(SimStatus.Timeout, s.Status);
            Assert.AreEqual(10, s.Tick);
        }

        [Test]
        public void LeavingBounds_SetsOutOfBounds()
        {
            _p.BoundsMax = new Fx2(1L << 16, 1L << 16);
            SimState s = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(30));
            int ticks = 0;
            while (s.Status == SimStatus.Flying)
            {
                Simulator.Step(ref s, _p, Coast);
                ticks++;
            }

            Assert.AreEqual(SimStatus.OutOfBounds, s.Status);
            Assert.AreEqual(5, ticks);
        }

        [Test]
        public void Step_IsNoOpOnceNotFlying()
        {
            _p.MaxTicks = 1;
            SimState s = TestUtil.StartAt(_p, 0, TestUtil.SpeedQ(5));
            Simulator.Step(ref s, _p, Full);
            Assert.AreEqual(SimStatus.Timeout, s.Status);
            SimState frozen = s;
            Simulator.Step(ref s, _p, Full);
            Assert.AreEqual(frozen.Tick, s.Tick);
            Assert.AreEqual(frozen.Pos, s.Pos);
            Assert.AreEqual(frozen.Speed, s.Speed);
            Assert.AreEqual(frozen.Propellant, s.Propellant);
        }

        [Test]
        public void Run_IsDeterministicAndRecordsEveryTick()
        {
            var plan = new Plan(new[]
            {
                new PlanNode(0, One, 0),
                new PlanNode(120, One, One / 3),
                new PlanNode(300, 0, -One / 2),
            });
            _p.MaxTicks = 500;
            SimState init = TestUtil.StartAt(_p, Bam.FromDegrees(30));

            Trajectory a = Simulator.Run(init, plan, _p);
            Trajectory b = Simulator.Run(init, plan, _p);

            Assert.AreEqual(SimStatus.Timeout, a.FinalStatus);
            Assert.AreEqual(501, a.Samples.Count);
            Assert.AreEqual(a.Samples.Count, b.Samples.Count);
            for (int i = 0; i < a.Samples.Count; i++)
            {
                Assert.AreEqual(i, a.Samples[i].Tick);
                Assert.AreEqual(a.Samples[i].Pos, b.Samples[i].Pos);
                Assert.AreEqual(a.Samples[i].Heading, b.Samples[i].Heading);
                Assert.AreEqual(a.Samples[i].Speed, b.Samples[i].Speed);
                Assert.AreEqual(a.Samples[i].Propellant, b.Samples[i].Propellant);
            }

            Assert.AreEqual(One, a.Samples[0].Throttle);
            Assert.AreEqual(One / 3, a.Samples[120].Lateral);
        }

        [Test]
        public void SimParams_ValidateRejectsDegenerateValues()
        {
            Assert.DoesNotThrow(() => SimParams.CreateDefault().Validate());
            SimParams bad = SimParams.CreateDefault();
            bad.TurnSpeedFloor = 0;
            Assert.Throws<ArgumentException>(() => bad.Validate());
            bad = SimParams.CreateDefault();
            bad.DryMass = 0;
            Assert.Throws<ArgumentException>(() => bad.Validate());
        }
    }
}
