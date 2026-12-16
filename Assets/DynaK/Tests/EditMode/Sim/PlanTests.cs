using NUnit.Framework;
using DynaK.Sim;

namespace DynaK.Tests
{
    public class PlanTests
    {
        private const int One = Fx.ControlOne;

        [Test]
        public void EmptyPlan_SamplesZero()
        {
            ControlSample c = Plan.Empty.Sample(123);
            Assert.AreEqual(0, c.Throttle);
            Assert.AreEqual(0, c.Lateral);
        }

        [Test]
        public void SingleNode_ClampsExtensionBothSides()
        {
            var plan = new Plan(new[] { new PlanNode(10, 1000, -2000) });
            foreach (int t in new[] { 0, 9, 10, 11, 100000 })
            {
                ControlSample c = plan.Sample(t);
                Assert.AreEqual(1000, c.Throttle);
                Assert.AreEqual(-2000, c.Lateral);
            }
        }

        [Test]
        public void LinearInterpolation_IsExactAtNodesAndRoundsBetween()
        {
            var plan = new Plan(new[] { new PlanNode(0, 0, 0), new PlanNode(4, One, -One) });
            Assert.AreEqual(0, plan.Sample(0).Throttle);
            Assert.AreEqual(One / 4, plan.Sample(1).Throttle);
            Assert.AreEqual(One / 2, plan.Sample(2).Throttle);
            Assert.AreEqual(One, plan.Sample(4).Throttle);
            Assert.AreEqual(-One / 2, plan.Sample(2).Lateral);
            Assert.AreEqual(-One, plan.Sample(4).Lateral);

            var odd = new Plan(new[] { new PlanNode(0, 0, 0), new PlanNode(3, 10, -10) });
            Assert.AreEqual(3, odd.Sample(1).Throttle);   // 3.33 -> 3
            Assert.AreEqual(7, odd.Sample(2).Throttle);   // 6.67 -> 7
            Assert.AreEqual(-3, odd.Sample(1).Lateral);
            Assert.AreEqual(-7, odd.Sample(2).Lateral);

            var tie = new Plan(new[] { new PlanNode(0, 0, 0), new PlanNode(2, 5, -5) });
            Assert.AreEqual(3, tie.Sample(1).Throttle);   // 2.5 -> 3 (ties away from zero)
            Assert.AreEqual(-3, tie.Sample(1).Lateral);
        }

        [Test]
        public void MultipleSegments_UseCorrectBracket()
        {
            var plan = new Plan(new[]
            {
                new PlanNode(0, 0, 0),
                new PlanNode(10, 1000, 0),
                new PlanNode(20, 1000, 500),
                new PlanNode(30, 0, 500),
            });
            Assert.AreEqual(500, plan.Sample(5).Throttle);
            Assert.AreEqual(1000, plan.Sample(15).Throttle);
            Assert.AreEqual(250, plan.Sample(15).Lateral);
            Assert.AreEqual(500, plan.Sample(25).Throttle);
            Assert.AreEqual(0, plan.Sample(30).Throttle);
            Assert.AreEqual(500, plan.Sample(99).Lateral);
        }

        [Test]
        public void Canonicalisation_SortsMergesAndClamps()
        {
            var plan = new Plan(new[]
            {
                new PlanNode(50, 10, 0),
                new PlanNode(-5, 20, 0),
                new PlanNode(50, 30, 0),
                new PlanNode(200, 2 * One, -3 * One),
            }, 100);
            Assert.AreEqual(3, plan.Count);
            Assert.AreEqual(0, plan[0].Tick);
            Assert.AreEqual(50, plan[1].Tick);
            Assert.AreEqual(30, plan[1].Throttle);
            Assert.AreEqual(100, plan[2].Tick);
            Assert.AreEqual(One, plan[2].Throttle);
            Assert.AreEqual(-One, plan[2].Lateral);
        }

        [Test]
        public void Interpolation_StaysWithinQuantisedRange()
        {
            var plan = new Plan(new[] { new PlanNode(0, One, One), new PlanNode(7, 0, -One) });
            for (int t = 0; t <= 8; t++)
            {
                ControlSample c = plan.Sample(t);
                Assert.That(c.Throttle, Is.InRange(0, One));
                Assert.That(c.Lateral, Is.InRange(-One, One));
            }
        }
    }
}
