using System;

namespace DynaK.Sim
{
    /// <summary>
    /// Pure-data level handed to <see cref="Simulator"/>: parameters, the baked (missile-radius-dilated)
    /// collision grid, and the target circle. Immutable once built; safe to share between runs.
    /// </summary>
    public sealed class SimLevel
    {
        public readonly SimParams Params;
        public readonly CollisionGrid Grid;
        public readonly bool HasTarget;
        public readonly Fx2 TargetCenter;
        public readonly long TargetRadius;

        public SimLevel(SimParams p, CollisionGrid grid, Fx2 targetCenter, long targetRadius)
            : this(p, grid, true, targetCenter, targetRadius)
        {
            if (targetRadius <= 0) throw new ArgumentException("targetRadius must be > 0");
        }

        private SimLevel(SimParams p, CollisionGrid grid, bool hasTarget, Fx2 targetCenter, long targetRadius)
        {
            if (p == null) throw new ArgumentNullException("p");
            p.Validate();
            Params = p;
            Grid = grid ?? CollisionGrid.Empty;
            if (!Grid.IsEmpty && Grid.CellSize != p.CellSize)
            {
                throw new ArgumentException("grid.CellSize must equal params.CellSize");
            }

            HasTarget = hasTarget;
            TargetCenter = targetCenter;
            TargetRadius = targetRadius;
        }

        /// <summary>Open field: no walls and no target. Only bounds and timeout can end a run.</summary>
        public static SimLevel Open(SimParams p)
        {
            return new SimLevel(p, null, false, default(Fx2), 0);
        }

        /// <summary>No walls, with a target circle.</summary>
        public static SimLevel WithTarget(SimParams p, Fx2 center, long radius)
        {
            return new SimLevel(p, null, center, radius);
        }
    }
}
