using System;

namespace DynaK.Sim
{
    /// <summary>
    /// Moves the missile through one tick's displacement in substeps of at most half a cell (per axis),
    /// so no wall at least one cell thick can be skipped at any speed.
    /// Priority inside a substep: wall, then target, then out of bounds.
    /// </summary>
    public static class GridMarch
    {
        /// <summary>
        /// Advances <paramref name="s"/>.Pos by (dx, dy). Always evaluates at least one substep, so a stationary
        /// missile is still tested against walls, target and bounds. On a wall the position stays at the last
        /// free substep; on target hit or out of bounds it is the substep that triggered the outcome.
        /// <paramref name="level"/> may be null for an open field.
        /// </summary>
        public static void Advance(ref SimState s, SimParams p, SimLevel level, long dx, long dy)
        {
            CollisionGrid grid = level == null || level.Grid.IsEmpty ? null : level.Grid;
            bool hasTarget = level != null && level.HasTarget;
            long half = Math.Max(1L, p.CellSize / 2);
            long ax = dx < 0 ? -dx : dx;
            long ay = dy < 0 ? -dy : dy;
            long longest = ax > ay ? ax : ay;
            long n = longest == 0 ? 1 : (longest + half - 1) / half;

            long x0 = s.Pos.X;
            long y0 = s.Pos.Y;
            long px = x0;
            long py = y0;
            for (long k = 1; k <= n; k++)
            {
                long x = n == 1 ? x0 + dx : x0 + Fx.RoundDiv(dx * k, n);
                long y = n == 1 ? y0 + dy : y0 + Fx.RoundDiv(dy * k, n);

                if (grid != null && grid.IsMoveBlocked(px, py, x, y))
                {
                    s.Pos = new Fx2(px, py);
                    s.Status = SimStatus.Crashed;
                    s.FailReason = FailReason.Crashed;
                    return;
                }

                if (hasTarget)
                {
                    long tx = x - level.TargetCenter.X;
                    long ty = y - level.TargetCenter.Y;
                    if (tx * tx + ty * ty <= level.TargetRadius * level.TargetRadius)
                    {
                        s.Pos = new Fx2(x, y);
                        s.Status = SimStatus.Hit;
                        s.ImpactSpeed = s.Speed;
                        s.FailReason = s.Speed >= p.MinImpactSpeed ? FailReason.None : FailReason.HitTooSlow;
                        return;
                    }
                }

                if (x < p.BoundsMin.X || x > p.BoundsMax.X || y < p.BoundsMin.Y || y > p.BoundsMax.Y)
                {
                    s.Pos = new Fx2(x, y);
                    s.Status = SimStatus.OutOfBounds;
                    s.FailReason = FailReason.OutOfBounds;
                    return;
                }

                px = x;
                py = y;
            }

            s.Pos = new Fx2(px, py);
        }
    }
}
