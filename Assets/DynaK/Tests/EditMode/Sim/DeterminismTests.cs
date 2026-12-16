using System;
using System.Linq;
using System.Reflection;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class DeterminismTests
    {
        private SimParams _p;
        private SimLevel _level;
        private SimState _start;
        private Plan _plan;

        [SetUp]
        public void SetUp()
        {
            _p = TestLevels.Params();
            _level = TestLevels.Dogleg(_p);
            _start = TestLevels.DoglegStart(_p);
            _plan = TestLevels.DoglegWinPlan();
        }

        // ---- planning preview and execution share one entry ----

        [Test]
        public void PlanningPreviewAndExecution_ProduceTheSameTrajectory()
        {
            Trajectory preview = Simulator.Run(_start, _plan, _level);
            Trajectory execution = Simulator.Run(_start, _plan, _level);

            Assert.AreEqual(preview.Hash, execution.Hash);
            Assert.AreEqual(preview.Samples.Count, execution.Samples.Count);
            for (int i = 0; i < preview.Samples.Count; i++)
            {
                Assert.AreEqual(preview.Samples[i].Pos, execution.Samples[i].Pos, "tick " + i);
                Assert.AreEqual(preview.Samples[i].Speed, execution.Samples[i].Speed, "tick " + i);
            }
        }

        [Test]
        public void SeparatelyBuiltButEqualInputs_GiveTheSameHash()
        {
            Trajectory a = Simulator.Run(_start, _plan, _level);

            SimParams p2 = TestLevels.Params();
            SimLevel level2 = TestLevels.Dogleg(p2);
            Plan plan2 = TestLevels.DoglegWinPlan();
            Trajectory b = Simulator.Run(TestLevels.DoglegStart(p2), plan2, level2);

            Assert.AreEqual(_level.Grid.Hash(), level2.Grid.Hash());
            Assert.AreEqual(a.Hash, b.Hash);
        }

        [Test]
        public void RunEqualsManualStepLoop_TickByTick()
        {
            Trajectory t = Simulator.Run(_start, _plan, _level);

            SimState s = _start;
            for (int i = 0; i < t.Samples.Count; i++)
            {
                TrajectorySample sample = t.Samples[i];
                ControlSample c = _plan.Sample(s.Tick);
                Assert.AreEqual(s.Tick, sample.Tick);
                Assert.AreEqual(s.Pos, sample.Pos, "tick " + i);
                Assert.AreEqual(s.Heading, sample.Heading, "tick " + i);
                Assert.AreEqual(s.Speed, sample.Speed, "tick " + i);
                Assert.AreEqual(s.Propellant, sample.Propellant, "tick " + i);
                Assert.AreEqual(c.Throttle, sample.Throttle, "tick " + i);
                Assert.AreEqual(c.Lateral, sample.Lateral, "tick " + i);
                if (s.Status != SimStatus.Flying)
                {
                    Assert.AreEqual(t.Samples.Count - 1, i);
                    break;
                }

                Simulator.Step(ref s, _level, c);
            }

            Assert.AreEqual(StateHash.Of(in s), StateHash.Of(in t.FinalState));
            Assert.AreEqual(t.FinalStatus, s.Status);
        }

        [Test]
        public void RunDoesNotMutateItsInputs()
        {
            ulong gridHash = _level.Grid.Hash();
            SimParams before = _p.Clone();
            int nodes = _plan.Count;
            ulong first = Simulator.Run(_start, _plan, _level).Hash;
            ulong second = Simulator.Run(_start, _plan, _level).Hash;

            Assert.AreEqual(first, second);
            Assert.AreEqual(gridHash, _level.Grid.Hash());
            Assert.AreEqual(nodes, _plan.Count);
            foreach (FieldInfo f in typeof(SimParams).GetFields(BindingFlags.Public | BindingFlags.Instance))
            {
                Assert.AreEqual(f.GetValue(before), f.GetValue(_p), f.Name);
            }
        }

        [Test]
        public void NodeOrderAndDuplicateTicks_CanonicaliseBeforeRunning()
        {
            var sorted = new[]
            {
                new PlanNode(0, Fx.ControlOne, 30000),
                new PlanNode(40, Fx.ControlOne, 0),
                new PlanNode(120, 0, -30000),
            };
            var shuffled = new[]
            {
                new PlanNode(120, 0, -30000),
                new PlanNode(40, 1234, 5),
                new PlanNode(0, Fx.ControlOne, 30000),
                new PlanNode(40, Fx.ControlOne, 0),
            };
            Trajectory a = Simulator.Run(_start, new Plan(sorted), _level);
            Trajectory b = Simulator.Run(_start, new Plan(shuffled), _level);
            Assert.AreEqual(a.Hash, b.Hash);
        }

        [Test]
        public void ExecutionSelfCheck_DetectsAnyDivergence()
        {
            Trajectory preview = Simulator.Run(_start, _plan, _level);

            Plan edited = TestLevels.DoglegPlan(20, 90, 20, 81);
            Assert.AreNotEqual(preview.Hash, Simulator.Run(_start, edited, _level).Hash);

            SimState nudged = _start;
            nudged.Pos = new Fx2(1, 0);
            Assert.AreNotEqual(preview.Hash, Simulator.Run(nudged, _plan, _level).Hash);

            SimParams p2 = TestLevels.Params();
            p2.MaxLateralForce += 1;
            Assert.AreNotEqual(preview.Hash, Simulator.Run(_start, _plan, TestLevels.Dogleg(p2)).Hash);
        }

        // ---- hash ----

        [Test]
        public void TrajectoryHash_ChangesWithEveryRecordedField()
        {
            Trajectory t = Simulator.Run(_start, _plan, _level);
            ulong baseline = t.ComputeHash();
            Assert.AreEqual(baseline, t.Hash);

            var tweaks = new Func<TrajectorySample, TrajectorySample>[]
            {
                s => With(s, tick: s.Tick + 1),
                s => With(s, pos: new Fx2(s.Pos.X + 1, s.Pos.Y)),
                s => With(s, pos: new Fx2(s.Pos.X, s.Pos.Y + 1)),
                s => With(s, heading: s.Heading + 1),
                s => With(s, speed: s.Speed + 1),
                s => With(s, propellant: s.Propellant + 1),
                s => With(s, throttle: s.Throttle + 1),
                s => With(s, lateral: s.Lateral + 1),
            };

            foreach (var tweak in tweaks)
            {
                var copy = new Trajectory();
                copy.Samples.AddRange(t.Samples);
                copy.FinalStatus = t.FinalStatus;
                copy.FailReason = t.FailReason;
                copy.ImpactSpeed = t.ImpactSpeed;
                copy.Samples[copy.Samples.Count / 2] = tweak(copy.Samples[copy.Samples.Count / 2]);
                Assert.AreNotEqual(baseline, copy.ComputeHash());
            }

            var statusChanged = new Trajectory();
            statusChanged.Samples.AddRange(t.Samples);
            statusChanged.FinalStatus = SimStatus.Crashed;
            statusChanged.FailReason = t.FailReason;
            statusChanged.ImpactSpeed = t.ImpactSpeed;
            Assert.AreNotEqual(baseline, statusChanged.ComputeHash());

            var truncated = new Trajectory();
            truncated.Samples.AddRange(t.Samples.Take(t.Samples.Count - 1));
            truncated.FinalStatus = t.FinalStatus;
            truncated.FailReason = t.FailReason;
            truncated.ImpactSpeed = t.ImpactSpeed;
            Assert.AreNotEqual(baseline, truncated.ComputeHash());
        }

        private static TrajectorySample With(TrajectorySample s, int? tick = null, Fx2? pos = null, uint? heading = null,
            long? speed = null, int? propellant = null, int? throttle = null, int? lateral = null)
        {
            var st = new SimState
            {
                Tick = tick ?? s.Tick,
                Pos = pos ?? s.Pos,
                Heading = heading ?? s.Heading,
                Speed = speed ?? s.Speed,
                Propellant = propellant ?? s.Propellant,
            };
            return new TrajectorySample(in st, new ControlSample(throttle ?? s.Throttle, lateral ?? s.Lateral));
        }

        [Test]
        public void StateHash_DistinguishesStates()
        {
            SimState a = _start;
            SimState b = _start;
            Assert.AreEqual(StateHash.Of(in a), StateHash.Of(in b));
            b.Status = SimStatus.Crashed;
            Assert.AreNotEqual(StateHash.Of(in a), StateHash.Of(in b));
            b = _start;
            b.ImpactSpeed = 1;
            Assert.AreNotEqual(StateHash.Of(in a), StateHash.Of(in b));
        }

        [Test]
        public void Trajectory_RecordsEveryTickFromStartToTerminalState()
        {
            Trajectory t = Simulator.Run(_start, _plan, _level);
            Assert.AreEqual(0, t.Samples[0].Tick);
            for (int i = 0; i < t.Samples.Count; i++)
            {
                Assert.AreEqual(i, t.Samples[i].Tick);
            }

            Assert.AreEqual(t.TickCount, t.FinalState.Tick);
            Assert.AreEqual(t.Samples[t.Samples.Count - 1].Pos, t.FinalState.Pos);
        }

        // ---- engine independence ----

        [Test]
        public void SimAssembly_ReferencesNoUnityEngine()
        {
            Assembly sim = typeof(Simulator).Assembly;
            foreach (AssemblyName n in sim.GetReferencedAssemblies())
            {
                Assert.IsFalse(n.Name.StartsWith("UnityEngine", StringComparison.Ordinal), n.Name);
                Assert.IsFalse(n.Name.StartsWith("UnityEditor", StringComparison.Ordinal), n.Name);
            }
        }

        [Test]
        public void SimulationStateTypes_HoldNoFloatingPointFields()
        {
            Type[] types =
            {
                typeof(SimState), typeof(SimParams), typeof(Fx2), typeof(PlanNode), typeof(ControlSample),
                typeof(TrajectorySample), typeof(Trajectory), typeof(SimLevel), typeof(Segment),
            };
            foreach (Type t in types)
            {
                foreach (FieldInfo f in t.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                {
                    Assert.AreNotEqual(typeof(float), f.FieldType, t.Name + "." + f.Name);
                    Assert.AreNotEqual(typeof(double), f.FieldType, t.Name + "." + f.Name);
                }
            }
        }
    }
}
