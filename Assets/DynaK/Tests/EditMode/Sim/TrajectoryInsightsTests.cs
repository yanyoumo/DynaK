using System.IO;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class TrajectoryInsightsTests
    {
        [Test]
        public void Analyse_DoglegWin_MeetsMinImpact_AndHasFuelLeft()
        {
            Trajectory t = TestLevels.DoglegWin();
            long min = TestLevels.Params().MinImpactSpeed;
            TrajectoryInsight i = TrajectoryInsights.Analyse(t, min);

            Assert.IsTrue(i.IsWin);
            Assert.IsTrue(i.HasImpact);
            Assert.IsTrue(i.MeetsMinImpact);
            Assert.AreEqual(SimStatus.Hit, i.FinalStatus);
            Assert.Greater(i.ImpactSpeed, 0);
            Assert.Greater(i.FinalPropellant, 0);
            Assert.IsFalse(i.Exhausted);
            Assert.AreEqual(-1, i.ExhaustionTick);
            Assert.Greater(i.RemainingFraction, 0.0);
            Assert.LessOrEqual(i.RemainingFraction, 1.0);
        }

        [Test]
        public void Analyse_Crash_ReportsFinalPos()
        {
            SimParams p = TestLevels.Params();
            Plan crashPlan = new Plan(new[]
            {
                new PlanNode(0, Fx.ControlOne, 0),
                new PlanNode(200, 0, 0),
            });
            Trajectory t = Simulator.Run(TestLevels.DoglegStart(p), crashPlan, TestLevels.Dogleg(p));
            TrajectoryInsight i = TrajectoryInsights.Analyse(t, p.MinImpactSpeed);

            Assert.AreEqual(SimStatus.Crashed, i.FinalStatus);
            Assert.IsFalse(i.HasImpact);
            Assert.IsFalse(i.IsWin);
            // Final position should be near the baffle at x≈8.
            double x = Fx.ToDouble(i.FinalPos.X, Fx.PosShift);
            Assert.Greater(x, 6.0);
            Assert.Less(x, 10.0);
        }

        [Test]
        public void PropellantFractions_MonotoneNonIncreasing_OnBurn()
        {
            Trajectory t = TestLevels.DoglegWin();
            double[] fracs = TrajectoryInsights.PropellantFractions(t, 16);
            Assert.AreEqual(16, fracs.Length);
            Assert.AreEqual(1.0, fracs[0], 1e-9);
            for (int i = 1; i < fracs.Length; i++)
            {
                Assert.LessOrEqual(fracs[i], fracs[i - 1] + 1e-12);
            }
        }

        [Test]
        public void Analyse_EmptyTrajectory_IsSafe()
        {
            var empty = new Trajectory();
            TrajectoryInsight i = TrajectoryInsights.Analyse(empty, 1);
            Assert.IsFalse(i.IsWin);
            Assert.IsFalse(i.Exhausted);
            Assert.AreEqual(-1, i.ExhaustionTick);
        }

        [Test]
        public void SampleLevels_ParseAndBake()
        {
            string[] ids = { "straight", "hairpin", "corridor", "thrifty", "dogleg" };
            string root = FindLevelsDir();
            Assert.IsNotNull(root, "could not find Assets/DynaK/Levels");

            foreach (string id in ids)
            {
                string path = Path.Combine(root, id + ".json");
                Assert.IsTrue(File.Exists(path), path);
                LevelSpec spec = LevelSpecJson.Parse(File.ReadAllText(path));
                Assert.AreEqual(id, spec.Id);
                BuiltLevel built = spec.Build();
                Assert.IsFalse(built.Level.Grid.IsEmpty, id);
                // Empty plan must still run without throwing.
                Trajectory t = Simulator.Run(built.Initial, Plan.Empty, built.Level);
                Assert.Greater(t.Samples.Count, 0, id);
            }
        }

        [Test]
        public void Thrifty_HasReducedPropellant()
        {
            string root = FindLevelsDir();
            LevelSpec spec = LevelSpecJson.Parse(File.ReadAllText(Path.Combine(root, "thrifty.json")));
            Assert.IsNotNull(spec.Params);
            Assert.IsTrue(spec.Params.HasPropellantMass0);
            Assert.AreEqual(0.22, spec.Params.PropellantMass0, 1e-9);
            BuiltLevel built = spec.Build();
            Assert.Less(built.Level.Params.PropellantMass0, TestLevels.Params().PropellantMass0);
        }

        private static string FindLevelsDir()
        {
            string[] candidates =
            {
                Path.Combine("Assets", "DynaK", "Levels"),
                Path.Combine("..", "..", "Assets", "DynaK", "Levels"),
                Path.Combine("..", "..", "..", "Assets", "DynaK", "Levels"),
            };
            string cwd = Directory.GetCurrentDirectory();
            foreach (string c in candidates)
            {
                string full = Path.GetFullPath(Path.Combine(cwd, c));
                if (Directory.Exists(full) && File.Exists(Path.Combine(full, "dogleg.json")))
                {
                    return full;
                }
            }

            // Walk up from the test assembly location.
            string dir = cwd;
            for (int i = 0; i < 8; i++)
            {
                string tryPath = Path.Combine(dir, "Assets", "DynaK", "Levels");
                if (Directory.Exists(tryPath) && File.Exists(Path.Combine(tryPath, "dogleg.json")))
                {
                    return tryPath;
                }

                DirectoryInfo parent = Directory.GetParent(dir);
                if (parent == null) break;
                dir = parent.FullName;
            }

            return null;
        }
    }
}
