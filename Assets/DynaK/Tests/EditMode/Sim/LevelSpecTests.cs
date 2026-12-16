using System;
using System.IO;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class LevelSpecTests
    {
        // Locked in M3 Golden_BakedDoglegGrid: same walls + bounds + default cellSize/radius.
        private const ulong DoglegGridHash = 0xd240c3fda43e54efUL;
        private const int DoglegWallCells = 2901;
        private const int DoglegBlockedCells = 14525;

        private static string FindRepoFile(string relativeFromRepoRoot)
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 8; i++)
            {
                string candidate = Path.GetFullPath(Path.Combine(dir, relativeFromRepoRoot));
                if (File.Exists(candidate))
                {
                    return candidate;
                }

                dir = Path.GetFullPath(Path.Combine(dir, ".."));
            }

            throw new FileNotFoundException("Could not find " + relativeFromRepoRoot + " walking up from " + TestContext.CurrentContext.TestDirectory);
        }

        private static LevelSpec DoglegSpec()
        {
            var spec = new LevelSpec
            {
                Id = "dogleg",
                DisplayName = "Dogleg",
                TargetX = 20,
                TargetY = 8,
                TargetRadius = 0.75,
                BoundsMinX = -30,
                BoundsMinY = -30,
                BoundsMaxX = 30,
                BoundsMaxY = 30,
            };
            spec.Walls.AddRange(new[]
            {
                new LevelSpec.SegmentMeters(-4, -14, 26, -14),
                new LevelSpec.SegmentMeters(26, -14, 26, 14),
                new LevelSpec.SegmentMeters(26, 14, -4, 14),
                new LevelSpec.SegmentMeters(-4, 14, -4, -14),
                new LevelSpec.SegmentMeters(8, -14, 8, 3),
                new LevelSpec.SegmentMeters(12, 12, 24, 12),
            });
            return spec;
        }

        [Test]
        public void DoglegJsonFile_BakesToGoldenGridHash()
        {
            string path = FindRepoFile("Assets/DynaK/Levels/dogleg.json");
            LevelSpec spec = LevelSpecJson.Parse(File.ReadAllText(path));
            BuiltLevel built = spec.Build();

            Assert.AreEqual("dogleg", spec.Id);
            Assert.AreEqual(DoglegWallCells, built.Level.Grid.WallCount);
            Assert.AreEqual(DoglegBlockedCells, built.Level.Grid.BlockedCount);
            Assert.AreEqual(DoglegGridHash, built.Level.Grid.Hash());
            Assert.AreEqual(new Fx2(0, 0), built.Initial.Pos);
            Assert.AreEqual(0u, built.Initial.Heading);
            Assert.AreEqual(0L, built.Initial.Speed);
            Assert.AreEqual(Fx.FromDouble(20, Fx.PosShift), built.Level.TargetCenter.X);
            Assert.AreEqual(Fx.FromDouble(8, Fx.PosShift), built.Level.TargetCenter.Y);
        }

        [Test]
        public void DoglegSpec_MatchesHandBuiltTestLevel()
        {
            BuiltLevel fromSpec = DoglegSpec().Build();
            SimLevel hand = TestLevels.Dogleg(TestLevels.Params());

            Assert.AreEqual(hand.Grid.Hash(), fromSpec.Level.Grid.Hash());
            Assert.AreEqual(hand.Params.CellSize, fromSpec.Level.Params.CellSize);
            Assert.AreEqual(hand.Params.MissileRadius, fromSpec.Level.Params.MissileRadius);
            Assert.AreEqual(hand.Params.BoundsMin, fromSpec.Level.Params.BoundsMin);
            Assert.AreEqual(hand.Params.BoundsMax, fromSpec.Level.Params.BoundsMax);
            Assert.AreEqual(hand.TargetCenter, fromSpec.Level.TargetCenter);
            Assert.AreEqual(hand.TargetRadius, fromSpec.Level.TargetRadius);
        }

        [Test]
        public void JsonRoundTrip_IsDeterministicAndPreservesBake()
        {
            LevelSpec a = DoglegSpec();
            a.WallHeight = 2.25;
            a.PreviewCamYawDeg = 12.5;
            a.SuggestedMaxNodes = 18;
            string json1 = LevelSpecJson.ToJson(a, pretty: true);
            LevelSpec b = LevelSpecJson.Parse(json1);
            string json2 = LevelSpecJson.ToJson(b, pretty: true);

            Assert.AreEqual(json1, json2);
            Assert.AreEqual(a.Build().Level.Grid.Hash(), b.Build().Level.Grid.Hash());
            Assert.AreEqual(2.25, b.WallHeight);
            Assert.AreEqual(12.5, b.PreviewCamYawDeg);
            Assert.AreEqual(18, b.SuggestedMaxNodes);
        }

        [Test]
        public void JsonRoundTrip_CompactAlsoWorks()
        {
            LevelSpec a = DoglegSpec();
            LevelSpec b = LevelSpecJson.Parse(LevelSpecJson.ToJson(a, pretty: false));
            Assert.AreEqual(a.Build().Level.Grid.Hash(), b.Build().Level.Grid.Hash());
        }

        [Test]
        public void ParamsOverride_IsAppliedAndRoundTripped()
        {
            LevelSpec spec = DoglegSpec();
            spec.Params = new LevelSpec.ParamsOverride
            {
                HasMinImpactSpeed = true,
                MinImpactSpeed = 12,
                HasMissileRadius = true,
                MissileRadius = 0.2,
                HasMaxTicks = true,
                MaxTicks = 2400,
            };

            BuiltLevel built = spec.Build();
            Assert.AreEqual(Fx.FromDouble(12, Fx.SpeedShift), built.Level.Params.MinImpactSpeed);
            Assert.AreEqual(Fx.FromDouble(0.2, Fx.PosShift), built.Level.Params.MissileRadius);
            Assert.AreEqual(2400, built.Level.Params.MaxTicks);
            // Larger radius changes the dilated grid.
            Assert.AreNotEqual(DoglegGridHash, built.Level.Grid.Hash());

            LevelSpec again = LevelSpecJson.Parse(LevelSpecJson.ToJson(spec));
            Assert.IsTrue(again.Params.HasMinImpactSpeed);
            Assert.AreEqual(12.0, again.Params.MinImpactSpeed);
            Assert.AreEqual(built.Level.Grid.Hash(), again.Build().Level.Grid.Hash());
        }

        [Test]
        public void UnknownJsonFields_AreIgnored()
        {
            string json = @"{
              ""id"": ""x"",
              ""displayName"": ""X"",
              ""startX"": 1, ""startY"": 2,
              ""initialHeadingDeg"": 90, ""initialSpeed"": 3,
              ""targetX"": 4, ""targetY"": 5, ""targetRadius"": 0.5,
              ""boundsMinX"": -1, ""boundsMinY"": -1, ""boundsMaxX"": 10, ""boundsMaxY"": 10,
              ""walls"": [],
              ""futureField"": { ""nested"": [1, 2, 3] },
              ""wallHeight"": 2
            }";
            LevelSpec spec = LevelSpecJson.Parse(json);
            Assert.AreEqual("x", spec.Id);
            Assert.AreEqual(1.0, spec.StartX);
            Assert.AreEqual(2.0, spec.WallHeight);
            BuiltLevel built = spec.Build();
            Assert.IsTrue(built.Level.Grid.IsEmpty);
            Assert.AreEqual(Bam.FromDegrees(90), built.Initial.Heading);
            Assert.AreEqual(Fx.FromDouble(3, Fx.SpeedShift), built.Initial.Speed);
        }

        [Test]
        public void WallOrder_DoesNotChangeBakeHash()
        {
            LevelSpec a = DoglegSpec();
            LevelSpec b = DoglegSpec();
            b.Walls.Reverse();
            Assert.AreEqual(a.Build().Level.Grid.Hash(), b.Build().Level.Grid.Hash());
        }

        [Test]
        public void DoglegJson_WinPlanStillWins()
        {
            BuiltLevel built = LevelSpecJson.Parse(File.ReadAllText(FindRepoFile("Assets/DynaK/Levels/dogleg.json"))).Build();
            Trajectory t = Simulator.Run(built.Initial, TestLevels.DoglegWinPlan(), built.Level);
            Assert.IsTrue(t.IsWin, t.FinalStatus + " " + t.FailReason);
            Assert.AreEqual(0x8c8a1213a526163dUL, t.Hash);
        }

        [Test]
        public void InvalidJson_ThrowsFormatException()
        {
            Assert.Throws<FormatException>(() => LevelSpecJson.Parse("{"));
            Assert.Throws<FormatException>(() => LevelSpecJson.Parse("[]"));
            Assert.Throws<ArgumentException>(() =>
            {
                var s = new LevelSpec { TargetRadius = 0 };
                s.BuildSimLevel();
            });
        }

        [Test]
        public void SampleFile_RoundTripsThroughWriter()
        {
            string path = FindRepoFile("Assets/DynaK/Levels/dogleg.json");
            LevelSpec loaded = LevelSpecJson.Parse(File.ReadAllText(path));
            LevelSpec again = LevelSpecJson.Parse(LevelSpecJson.ToJson(loaded, pretty: true));
            Assert.AreEqual(loaded.Build().Level.Grid.Hash(), again.Build().Level.Grid.Hash());
            Assert.AreEqual(loaded.DisplayName, again.DisplayName);
            Assert.AreEqual(loaded.Walls.Count, again.Walls.Count);
        }
    }
}
