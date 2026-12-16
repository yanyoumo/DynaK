using System;
using System.Collections.Generic;

namespace DynaK.Sim
{
    /// <summary>
    /// Pure helpers for mutating a <see cref="Plan"/>. Every method returns a new canonical plan
    /// (sorted, clamped, same-tick merged). Used by the planning UI; no Unity types.
    /// </summary>
    public static class PlanEditing
    {
        public static Plan SetNodes(IEnumerable<PlanNode> nodes, int maxTick)
        {
            return new Plan(nodes, maxTick);
        }

        public static Plan AddOrReplace(Plan plan, int tick, int throttle, int lateral, int maxTick)
        {
            var list = Copy(plan);
            list.Add(new PlanNode(tick, throttle, lateral));
            return new Plan(list, maxTick);
        }

        public static Plan RemoveAtTick(Plan plan, int tick, int maxTick)
        {
            var list = Copy(plan);
            list.RemoveAll(n => n.Tick == tick);
            return new Plan(list, maxTick);
        }

        public static Plan RemoveSelected(Plan plan, ICollection<int> ticks, int maxTick)
        {
            var list = Copy(plan);
            list.RemoveAll(n => ticks.Contains(n.Tick));
            return new Plan(list, maxTick);
        }

        /// <summary>
        /// Moves the node at <paramref name="fromTick"/> to <paramref name="toTick"/> (snapped by the caller).
        /// If another node already occupies <paramref name="toTick"/>, the moved node wins (last write).
        /// </summary>
        public static Plan MoveTick(Plan plan, int fromTick, int toTick, int maxTick)
        {
            var list = Copy(plan);
            int idx = list.FindIndex(n => n.Tick == fromTick);
            if (idx < 0) return plan;
            PlanNode node = list[idx];
            list.RemoveAt(idx);
            list.RemoveAll(n => n.Tick == toTick);
            list.Add(new PlanNode(toTick, node.Throttle, node.Lateral));
            return new Plan(list, maxTick);
        }

        public static Plan SetValues(Plan plan, int tick, int throttle, int lateral, int maxTick)
        {
            var list = Copy(plan);
            int idx = list.FindIndex(n => n.Tick == tick);
            if (idx < 0)
            {
                list.Add(new PlanNode(tick, throttle, lateral));
            }
            else
            {
                list[idx] = new PlanNode(tick, throttle, lateral);
            }

            return new Plan(list, maxTick);
        }

        public static int SnapTick(double timeSeconds, int ticksPerSecond, int maxTick)
        {
            if (ticksPerSecond <= 0) throw new ArgumentException("ticksPerSecond must be > 0");
            int tick = (int)Math.Round(timeSeconds * ticksPerSecond, MidpointRounding.AwayFromZero);
            return Fx.Clamp(tick, 0, maxTick);
        }

        public static int SnapTick(int tick, int maxTick)
        {
            return Fx.Clamp(tick, 0, maxTick);
        }

        public static double TickToSeconds(int tick, int ticksPerSecond)
        {
            return tick / (double)ticksPerSecond;
        }

        public static int FindNearestNode(Plan plan, int tick, int maxDistanceTicks)
        {
            int best = -1;
            int bestDist = int.MaxValue;
            for (int i = 0; i < plan.Count; i++)
            {
                int d = Math.Abs(plan[i].Tick - tick);
                if (d <= maxDistanceTicks && d < bestDist)
                {
                    bestDist = d;
                    best = plan[i].Tick;
                }
            }

            return best;
        }

        private static List<PlanNode> Copy(Plan plan)
        {
            var list = new List<PlanNode>(plan.Count);
            for (int i = 0; i < plan.Count; i++)
            {
                list.Add(plan[i]);
            }

            return list;
        }
    }
}
