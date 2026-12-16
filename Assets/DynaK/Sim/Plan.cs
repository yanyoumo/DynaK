using System;
using System.Collections.Generic;

namespace DynaK.Sim
{
    /// <summary>
    /// Time-ordered control nodes, sampled per tick with integer linear interpolation.
    /// Construction canonicalises the input: ticks clamped to [0, maxTick], values clamped to the
    /// quantised range, nodes sorted by tick (stable), and nodes sharing a tick merged (last one wins).
    /// </summary>
    public sealed class Plan
    {
        public static readonly Plan Empty = new Plan(new PlanNode[0]);

        private readonly PlanNode[] _nodes;

        public Plan(IEnumerable<PlanNode> nodes, int maxTick = int.MaxValue)
        {
            var list = new List<PlanNode>();
            foreach (PlanNode n in nodes)
            {
                list.Add(new PlanNode(
                    Fx.Clamp(n.Tick, 0, maxTick),
                    Fx.Clamp(n.Throttle, 0, Fx.ControlOne),
                    Fx.Clamp(n.Lateral, -Fx.ControlOne, Fx.ControlOne)));
            }

            var order = new int[list.Count];
            for (int i = 0; i < order.Length; i++)
            {
                order[i] = i;
            }

            Array.Sort(order, (a, b) =>
            {
                int c = list[a].Tick.CompareTo(list[b].Tick);
                return c != 0 ? c : a.CompareTo(b);
            });

            var merged = new List<PlanNode>(list.Count);
            foreach (int idx in order)
            {
                PlanNode n = list[idx];
                if (merged.Count > 0 && merged[merged.Count - 1].Tick == n.Tick)
                {
                    merged[merged.Count - 1] = n;
                }
                else
                {
                    merged.Add(n);
                }
            }

            _nodes = merged.ToArray();
        }

        public int Count
        {
            get { return _nodes.Length; }
        }

        public PlanNode this[int index]
        {
            get { return _nodes[index]; }
        }

        public ControlSample Sample(int tick)
        {
            int n = _nodes.Length;
            if (n == 0)
            {
                return new ControlSample(0, 0);
            }

            if (tick <= _nodes[0].Tick)
            {
                return new ControlSample(_nodes[0].Throttle, _nodes[0].Lateral);
            }

            PlanNode last = _nodes[n - 1];
            if (tick >= last.Tick)
            {
                return new ControlSample(last.Throttle, last.Lateral);
            }

            // Largest i with _nodes[i].Tick <= tick; i + 1 exists because tick < last.Tick.
            int lo = 0;
            int hi = n - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) >> 1;
                if (_nodes[mid].Tick <= tick)
                {
                    lo = mid;
                }
                else
                {
                    hi = mid;
                }
            }

            PlanNode a = _nodes[lo];
            PlanNode b = _nodes[lo + 1];
            long span = b.Tick - a.Tick;
            long off = tick - a.Tick;
            return new ControlSample(
                a.Throttle + (int)Fx.RoundDiv((long)(b.Throttle - a.Throttle) * off, span),
                a.Lateral + (int)Fx.RoundDiv((long)(b.Lateral - a.Lateral) * off, span));
        }
    }
}
