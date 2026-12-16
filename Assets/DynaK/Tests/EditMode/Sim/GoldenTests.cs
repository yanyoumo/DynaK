using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    /// <summary>
    /// Bit-exact regression anchors. Everything is integer arithmetic, so these values must be identical on every
    /// platform and runtime. A failure means a simulation rule, a parameter default, the sine table or the baker
    /// changed: if that was intended, regenerate the constants deliberately (and say so in the commit).
    /// </summary>
    public class GoldenTests
    {
        private static void AssertGolden(Trajectory t, SimStatus status, FailReason reason, int ticks, long x, long y, uint heading,
            long speed, int propellant, long impact, ulong hash)
        {
            string actual = "status=" + t.FinalStatus + " reason=" + t.FailReason + " ticks=" + t.TickCount
                + " pos=(" + t.FinalState.Pos.X + "," + t.FinalState.Pos.Y + ") heading=" + t.FinalState.Heading
                + " speed=" + t.FinalState.Speed + " prop=" + t.FinalState.Propellant + " impact=" + t.ImpactSpeed
                + " hash=0x" + t.Hash.ToString("x16");
            Assert.AreEqual(status, t.FinalStatus, actual);
            Assert.AreEqual(reason, t.FailReason, actual);
            Assert.AreEqual(ticks, t.TickCount, actual);
            Assert.AreEqual(new Fx2(x, y), t.FinalState.Pos, actual);
            Assert.AreEqual(heading, t.FinalState.Heading, actual);
            Assert.AreEqual(speed, t.FinalState.Speed, actual);
            Assert.AreEqual(propellant, t.FinalState.Propellant, actual);
            Assert.AreEqual(impact, t.ImpactSpeed, actual);
            Assert.AreEqual(hash, t.Hash, actual);
            Assert.AreEqual(t.Hash, t.ComputeHash(), "stored hash matches recomputation");
        }

        [Test]
        public void Golden_DoglegWin()
        {
            AssertGolden(TestLevels.DoglegWin(), SimStatus.Hit, FailReason.None, 208, 1272177, 554102, 255809076u, 110021, 298329, 110021, 0x8c8a1213a526163dUL);
        }

        [Test]
        public void Golden_DoglegStraightIntoBaffle_Crashes()
        {
            SimParams p = TestLevels.Params();
            Plan plan = new Plan(new[] { new PlanNode(0, Fx.ControlOne, 0), new PlanNode(60, 0, 0) });
            Trajectory t = Simulator.Run(TestLevels.DoglegStart(p), plan, TestLevels.Dogleg(p));
            AssertGolden(t, SimStatus.Crashed, FailReason.Crashed, 226, 513796, 0, 0u, 18724, 398079, 0, 0x67d3079def20778bUL);
        }

        [Test]
        public void Golden_ShortBurn_HitsTooSlow()
        {
            SimParams p = TestLevels.Params();
            Plan plan = new Plan(new[] { new PlanNode(0, Fx.ControlOne, 0), new PlanNode(20, 0, 0) });
            Trajectory t = Simulator.Run(TestLevels.DoglegStart(p), plan, TestLevels.Straight(p));
            AssertGolden(t, SimStatus.Hit, FailReason.HitTooSlow, 275, 229707, 0, 0u, 6414, 412080, 6414, 0x083b98689a729fe6UL);
        }

        [Test]
        public void Golden_FullBurnLeavesBounds()
        {
            SimParams p = TestLevels.Params();
            Plan plan = new Plan(new[] { new PlanNode(0, Fx.ControlOne, 4000), new PlanNode(600, Fx.ControlOne, -4000) });
            Trajectory t = Simulator.Run(SimState.CreateInitial(p, new Fx2(0, 0), Bam.FromDegrees(90), 0), plan, SimLevel.Open(p));
            AssertGolden(t, SimStatus.OutOfBounds, FailReason.OutOfBounds, 221, -571658, 1967338, 1284487993u, 142307, 264730, 0, 0xa009d90e4df931f1UL);
        }

        [Test]
        public void Golden_SlowWeave_TimesOut()
        {
            SimParams p = TestLevels.Params();
            p.MaxTicks = 900;
            Plan plan = new Plan(new[]
            {
                new PlanNode(0, 9000, 20000),
                new PlanNode(200, 0, -45000),
                new PlanNode(500, 3000, 12000),
                new PlanNode(800, 0, -65536),
            });
            Trajectory t = Simulator.Run(SimState.CreateInitial(p, new Fx2(0, 0), Bam.FromDegrees(30), TestUtil.SpeedQ(1.5)), plan, SimLevel.Open(p));
            AssertGolden(t, SimStatus.Timeout, FailReason.Timeout, 900, 604192, -293469, 1698588087u, 23039, 399790, 0, 0x3e670e4f1d55e090UL);
        }

        [Test]
        public void Golden_BakedDoglegGrid()
        {
            CollisionGrid g = TestLevels.Dogleg(TestLevels.Params()).Grid;
            Assert.AreEqual(2901, g.WallCount, "wall cells");
            Assert.AreEqual(14525, g.BlockedCount, "blocked cells");
            Assert.AreEqual(0xd240c3fda43e54efUL, g.Hash(), "grid hash 0x" + g.Hash().ToString("x16"));
        }

        [Test]
        public void Golden_TrigTable()
        {
            ulong h = Fnv64.Offset;
            for (uint i = 0; i < 65536; i++)
            {
                uint bam = unchecked(i * 65537u + 12345u);
                h = Fnv64.Mix(h, Bam.Sin(bam));
                h = Fnv64.Mix(h, Bam.Cos(bam));
            }

            Assert.AreEqual(0x1f522146c6502db4UL, h, "trig hash 0x" + h.ToString("x16"));
        }

        [Test]
        public void Fnv64_MatchesReferenceVectors()
        {
            Assert.AreEqual(0xa8c7f832281a39c5UL, Fnv64.Mix(Fnv64.Offset, 0UL));
            Assert.AreEqual(0x0c6d4496e17859d5UL, Fnv64.Mix(Fnv64.Offset, 0x0102030405060708UL));
            Assert.AreEqual(0x8cf51a8bfca3883dUL, Fnv64.Mix(Fnv64.Offset, -1L));
            Assert.AreEqual(Fnv64.Mix(Fnv64.Offset, -1L), Fnv64.Mix(Fnv64.Offset, -1));
            Assert.AreEqual(Fnv64.Mix(Fnv64.Offset, 7UL), Fnv64.Mix(Fnv64.Offset, 7u));
        }
    }
}
