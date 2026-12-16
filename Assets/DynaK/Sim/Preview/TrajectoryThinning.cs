using System;
using System.Collections.Generic;

namespace DynaK.Sim
{
    /// <summary>
    /// Conservative world-space thinning of trajectory samples for preview polylines.
    /// Keeps the first and last sample and any sample whose plane distance from the last kept
    /// point is at least <paramref name="minDist"/> (position units). Camera-aware pixel thinning
    /// can further drop points in the Game layer; this pass is enough for stable, engine-free tests.
    /// </summary>
    public static class TrajectoryThinning
    {
        /// <summary>
        /// Returns ascending indices into <paramref name="samples"/>. Never empty when the input is non-empty.
        /// </summary>
        public static int[] Thin(IReadOnlyList<TrajectorySample> samples, long minDist)
        {
            if (samples == null) throw new ArgumentNullException("samples");
            int n = samples.Count;
            if (n == 0) return Array.Empty<int>();
            if (n == 1 || minDist <= 0)
            {
                var all = new int[n];
                for (int i = 0; i < n; i++) all[i] = i;
                return all;
            }

            long minDistSq = minDist * minDist;
            var kept = new List<int>(Math.Min(n, 256)) { 0 };
            Fx2 last = samples[0].Pos;
            for (int i = 1; i < n - 1; i++)
            {
                Fx2 p = samples[i].Pos;
                long dx = p.X - last.X;
                long dy = p.Y - last.Y;
                if (dx * dx + dy * dy >= minDistSq)
                {
                    kept.Add(i);
                    last = p;
                }
            }

            int lastIndex = n - 1;
            if (kept[kept.Count - 1] != lastIndex)
            {
                kept.Add(lastIndex);
            }

            return kept.ToArray();
        }

        /// <summary>
        /// Suggests a world-space thinning distance from a worst-case pixels-per-metre density:
        /// keep points about one screen pixel apart on the ground plane.
        /// </summary>
        public static long MinDistFromPxPerMeter(double worstCasePxPerMeter)
        {
            if (worstCasePxPerMeter <= 0) throw new ArgumentException("pxPerMeter must be > 0");
            double meters = 1.0 / worstCasePxPerMeter;
            long q = Fx.FromDouble(meters, Fx.PosShift);
            return q < 1 ? 1 : q;
        }
    }
}
