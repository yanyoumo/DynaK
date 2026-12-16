using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class ExecutionGateTests
    {
        [Test]
        public void Prepare_WithVerify_MatchesPreviewHash_OnDoglegWin()
        {
            SimParams p = TestLevels.Params();
            SimState initial = TestLevels.DoglegStart(p);
            SimLevel level = TestLevels.Dogleg(p);
            Plan plan = TestLevels.DoglegWinPlan();
            Trajectory preview = Simulator.Run(initial, plan, level);

            ExecutionOutcome outcome = ExecutionGate.Prepare(preview, initial, plan, level, verifyConsistency: true);

            Assert.IsTrue(outcome.ConsistencyOk);
            Assert.IsFalse(outcome.ReusedPreview);
            Assert.AreEqual(preview.Hash, outcome.PreviewHash);
            Assert.AreEqual(preview.Hash, outcome.ExecutionHash);
            Assert.AreEqual(0x8c8a1213a526163dUL, outcome.ExecutionHash);
            Assert.IsTrue(outcome.IsWin);
            Assert.AreEqual(SimStatus.Hit, outcome.FinalStatus);
            Assert.AreEqual(FailReason.None, outcome.FailReason);
        }

        [Test]
        public void Prepare_WithoutVerify_ReusesPreviewInstance()
        {
            Trajectory preview = TestLevels.DoglegWin();
            SimParams p = TestLevels.Params();
            ExecutionOutcome outcome = ExecutionGate.Prepare(
                preview,
                TestLevels.DoglegStart(p),
                TestLevels.DoglegWinPlan(),
                TestLevels.Dogleg(p),
                verifyConsistency: false);

            Assert.IsTrue(outcome.ConsistencyOk);
            Assert.IsTrue(outcome.ReusedPreview);
            Assert.AreSame(preview, outcome.Trajectory);
            Assert.AreEqual(preview.Hash, outcome.ExecutionHash);
        }

        [Test]
        public void Prepare_NullPreview_RunsFresh()
        {
            SimParams p = TestLevels.Params();
            SimState initial = TestLevels.DoglegStart(p);
            SimLevel level = TestLevels.Dogleg(p);
            Plan plan = TestLevels.DoglegWinPlan();

            ExecutionOutcome outcome = ExecutionGate.Prepare(null, initial, plan, level, verifyConsistency: true);

            Assert.IsTrue(outcome.ConsistencyOk);
            Assert.IsFalse(outcome.ReusedPreview);
            Assert.IsTrue(outcome.IsWin);
            Assert.AreEqual(0x8c8a1213a526163dUL, outcome.ExecutionHash);
        }

        [Test]
        public void Prepare_EmptyPlan_IsConsistent()
        {
            SimParams p = TestLevels.Params();
            SimState initial = TestLevels.DoglegStart(p);
            SimLevel level = TestLevels.Dogleg(p);
            Plan plan = Plan.Empty;
            Trajectory preview = Simulator.Run(initial, plan, level);

            ExecutionOutcome outcome = ExecutionGate.Prepare(preview, initial, plan, level, verifyConsistency: true);

            Assert.IsTrue(outcome.ConsistencyOk);
            Assert.AreEqual(preview.Hash, outcome.ExecutionHash);
            Assert.AreEqual(preview.FinalStatus, outcome.FinalStatus);
        }

        [Test]
        public void DescribeOutcome_WinAndFailLabels()
        {
            Trajectory win = TestLevels.DoglegWin();
            var winOutcome = new ExecutionOutcome(win, win.Hash, win.Hash, true, false);
            Assert.AreEqual("Win", ExecutionGate.DescribeOutcome(winOutcome));

            SimParams p = TestLevels.Params();
            // Full throttle straight into the baffle → crash.
            Plan crashPlan = new Plan(new[]
            {
                new PlanNode(0, Fx.ControlOne, 0),
                new PlanNode(200, 0, 0),
            });
            Trajectory crash = Simulator.Run(TestLevels.DoglegStart(p), crashPlan, TestLevels.Dogleg(p));
            var crashOutcome = new ExecutionOutcome(crash, crash.Hash, crash.Hash, true, false);
            Assert.AreEqual(SimStatus.Crashed, crash.FinalStatus);
            Assert.AreEqual("Crashed into wall", ExecutionGate.DescribeOutcome(crashOutcome));
        }

        [Test]
        public void GamePhase_ValuesMatchPlanContract()
        {
            Assert.AreEqual(0, (int)GamePhase.Planning);
            Assert.AreEqual(1, (int)GamePhase.Executing);
            Assert.AreEqual(2, (int)GamePhase.Result);
        }
    }
}
