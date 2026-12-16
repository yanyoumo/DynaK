using System.Collections.Generic;
using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class PlanEditingTests
    {
        private const int Max = 1000;
        private const int One = Fx.ControlOne;

        [Test]
        public void AddOrReplace_SnapsCanonicalAndMergesSameTick()
        {
            Plan plan = Plan.Empty;
            plan = PlanEditing.AddOrReplace(plan, 10, One, 0, Max);
            plan = PlanEditing.AddOrReplace(plan, 10, One / 2, 100, Max);
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual(One / 2, plan[0].Throttle);
            Assert.AreEqual(100, plan[0].Lateral);
        }

        [Test]
        public void MoveTick_RelocatesAndOverwritesDestination()
        {
            Plan plan = new Plan(new[]
            {
                new PlanNode(0, One, 0),
                new PlanNode(50, One / 2, 10),
                new PlanNode(80, 0, -One),
            }, Max);
            plan = PlanEditing.MoveTick(plan, 50, 80, Max);
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual(0, plan[0].Tick);
            Assert.AreEqual(80, plan[1].Tick);
            Assert.AreEqual(One / 2, plan[1].Throttle);
            Assert.AreEqual(10, plan[1].Lateral);
        }

        [Test]
        public void RemoveAtTick_LeavesOthers()
        {
            Plan plan = new Plan(new[]
            {
                new PlanNode(0, One, 0),
                new PlanNode(40, One, 1),
                new PlanNode(90, 0, 0),
            }, Max);
            plan = PlanEditing.RemoveAtTick(plan, 40, Max);
            Assert.AreEqual(2, plan.Count);
            Assert.AreEqual(0, plan[0].Tick);
            Assert.AreEqual(90, plan[1].Tick);
        }

        [Test]
        public void SnapTick_RoundsAndClamps()
        {
            Assert.AreEqual(120, PlanEditing.SnapTick(1.002, 120, 10000));
            Assert.AreEqual(0, PlanEditing.SnapTick(-2, 100));
            Assert.AreEqual(100, PlanEditing.SnapTick(999, 100));
        }

        [Test]
        public void FindNearestNode_RespectsWindow()
        {
            Plan plan = new Plan(new[] { new PlanNode(0, 0, 0), new PlanNode(100, 0, 0) }, Max);
            Assert.AreEqual(100, PlanEditing.FindNearestNode(plan, 104, 10));
            Assert.AreEqual(-1, PlanEditing.FindNearestNode(plan, 50, 10));
        }

        [Test]
        public void History_UndoRedo_RestoresPlans()
        {
            var history = new PlanHistory(Plan.Empty);
            Plan a = PlanEditing.AddOrReplace(history.Current, 0, One, 0, Max);
            history.Commit(a);
            Plan b = PlanEditing.AddOrReplace(history.Current, 30, One / 2, One, Max);
            history.Commit(b);

            Assert.AreEqual(2, history.Current.Count);
            Assert.IsTrue(history.CanUndo);
            history.Undo();
            Assert.AreEqual(1, history.Current.Count);
            history.Undo();
            Assert.AreEqual(0, history.Current.Count);
            Assert.IsFalse(history.CanUndo);
            Assert.IsTrue(history.CanRedo);
            history.Redo();
            Assert.AreEqual(1, history.Current.Count);
            history.Redo();
            Assert.AreEqual(2, history.Current.Count);
            Assert.IsFalse(history.CanRedo);
        }

        [Test]
        public void History_CommitClearsRedo()
        {
            var history = new PlanHistory(Plan.Empty);
            history.Commit(PlanEditing.AddOrReplace(history.Current, 0, One, 0, Max));
            history.Commit(PlanEditing.AddOrReplace(history.Current, 10, One, 0, Max));
            history.Undo();
            Assert.IsTrue(history.CanRedo);
            history.Commit(PlanEditing.AddOrReplace(history.Current, 5, 0, 0, Max));
            Assert.IsFalse(history.CanRedo);
            Assert.AreEqual(2, history.Current.Count);
        }

        [Test]
        public void Editing_DoesNotChangeSimulatorDeterminism()
        {
            BuiltLevel level = LevelSpecJson.Parse(
                System.IO.File.ReadAllText(FindDogleg())).Build();
            Plan plan = TestLevels.DoglegWinPlan();
            var history = new PlanHistory(plan);
            history.Commit(PlanEditing.AddOrReplace(history.Current, 15, One, 1000, level.Level.Params.MaxTicks));
            history.Undo();
            Trajectory t = Simulator.Run(level.Initial, history.Current, level.Level);
            Assert.AreEqual(0x8c8a1213a526163dUL, t.Hash);
        }

        private static string FindDogleg()
        {
            string dir = TestContext.CurrentContext.TestDirectory;
            for (int i = 0; i < 8; i++)
            {
                string c = System.IO.Path.GetFullPath(System.IO.Path.Combine(dir, "Assets/DynaK/Levels/dogleg.json"));
                if (System.IO.File.Exists(c)) return c;
                // walk up
                string up = System.IO.Path.GetFullPath(System.IO.Path.Combine(dir, ".."));
                c = System.IO.Path.GetFullPath(System.IO.Path.Combine(up, "Assets/DynaK/Levels/dogleg.json"));
                if (System.IO.File.Exists(c)) return c;
                dir = up;
            }

            throw new System.IO.FileNotFoundException("dogleg.json");
        }
    }
}
