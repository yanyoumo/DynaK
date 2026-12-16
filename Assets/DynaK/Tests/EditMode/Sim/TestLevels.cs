using DynaK.Sim;

namespace DynaK.Tests
{
    /// <summary>Hand-built levels and plans shared by collision, golden, determinism and perf tests.</summary>
    internal static class TestLevels
    {
        public static long M(double meters)
        {
            return Fx.FromDouble(meters, Fx.PosShift);
        }

        public static SimParams Params()
        {
            SimParams p = SimParams.CreateDefault();
            p.BoundsMin = new Fx2(M(-30), M(-30));
            p.BoundsMax = new Fx2(M(30), M(30));
            return p;
        }

        private static Segment S(double ax, double ay, double bx, double by)
        {
            return new Segment(M(ax), M(ay), M(bx), M(by));
        }

        /// <summary>
        /// Walled arena with a baffle between the start (0,0) and the target (20,8):
        /// the missile has to climb over the baffle tip, then drop onto the target below a ceiling wall.
        /// </summary>
        public static SimLevel Dogleg(SimParams p)
        {
            var walls = new[]
            {
                S(-4, -14, 26, -14), S(26, -14, 26, 14), S(26, 14, -4, 14), S(-4, 14, -4, -14),
                S(8, -14, 8, 3),
                S(12, 12, 24, 12),
            };
            CollisionGrid grid = CollisionGrid.Bake(walls, p.BoundsMin, p.BoundsMax, p.CellSize, p.MissileRadius);
            return new SimLevel(p, grid, new Fx2(M(20), M(8)), M(0.75));
        }

        public static SimState DoglegStart(SimParams p)
        {
            return SimState.CreateInitial(p, new Fx2(0, 0), 0, 0);
        }

        /// <summary>Full throttle until tick <paramref name="burnTicks"/>; lateral +/- pulses.</summary>
        public static Plan DoglegPlan(int leftTicks, int rightStart, int rightTicks, int burnTicks, int leftCmd = 30000, int rightCmd = -30000)
        {
            const int one = Fx.ControlOne;
            return new Plan(new[]
            {
                new PlanNode(0, one, leftCmd),
                new PlanNode(leftTicks, one, 0),
                new PlanNode(rightStart, one, rightCmd),
                new PlanNode(rightStart + rightTicks, one, 0),
                new PlanNode(burnTicks, 0, 0),
            });
        }

        public static Plan DoglegWinPlan()
        {
            return DoglegPlan(20, 90, 20, 80);
        }

        public static Trajectory DoglegWin()
        {
            SimParams p = Params();
            return Simulator.Run(DoglegStart(p), DoglegWinPlan(), Dogleg(p));
        }

        /// <summary>Open arena with a target 4 m ahead and a short burn, so the missile arrives below the minimum impact speed.</summary>
        public static SimLevel Straight(SimParams p)
        {
            return SimLevel.WithTarget(p, new Fx2(M(4), 0), M(0.5));
        }
    }
}
