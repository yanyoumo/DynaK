using System.Collections.Generic;

namespace DynaK.Sim
{
    /// <summary>
    /// Read-only analysis of a <see cref="Trajectory"/> for UX (propellant bar, impact marker, min-speed badge).
    /// Never mutates samples or hashes.
    /// </summary>
    public readonly struct TrajectoryInsight
    {
        public readonly int InitialPropellant;
        public readonly int FinalPropellant;
        public readonly int ExhaustionTick;
        public readonly bool Exhausted;
        public readonly Fx2 FinalPos;
        public readonly long FinalSpeed;
        public readonly long ImpactSpeed;
        public readonly long MinImpactSpeed;
        public readonly bool MeetsMinImpact;
        public readonly bool HasImpact;
        public readonly SimStatus FinalStatus;
        public readonly FailReason FailReason;
        public readonly bool IsWin;

        public TrajectoryInsight(
            int initialPropellant,
            int finalPropellant,
            int exhaustionTick,
            bool exhausted,
            Fx2 finalPos,
            long finalSpeed,
            long impactSpeed,
            long minImpactSpeed,
            bool meetsMinImpact,
            bool hasImpact,
            SimStatus finalStatus,
            FailReason failReason,
            bool isWin)
        {
            InitialPropellant = initialPropellant;
            FinalPropellant = finalPropellant;
            ExhaustionTick = exhaustionTick;
            Exhausted = exhausted;
            FinalPos = finalPos;
            FinalSpeed = finalSpeed;
            ImpactSpeed = impactSpeed;
            MinImpactSpeed = minImpactSpeed;
            MeetsMinImpact = meetsMinImpact;
            HasImpact = hasImpact;
            FinalStatus = finalStatus;
            FailReason = failReason;
            IsWin = isWin;
        }

        /// <summary>Remaining propellant as 0..1 relative to the initial sample (0 if started empty).</summary>
        public double RemainingFraction
        {
            get
            {
                if (InitialPropellant <= 0) return FinalPropellant > 0 ? 1.0 : 0.0;
                return FinalPropellant / (double)InitialPropellant;
            }
        }
    }

    public static class TrajectoryInsights
    {
        /// <summary>
        /// Analyse a trajectory. <paramref name="minImpactSpeed"/> should be the level's threshold
        /// (same value used for win checks / preview colouring).
        /// </summary>
        public static TrajectoryInsight Analyse(Trajectory traj, long minImpactSpeed)
        {
            if (traj == null || traj.Samples.Count == 0)
            {
                return new TrajectoryInsight(
                    0, 0, -1, false, default(Fx2), 0, 0, minImpactSpeed, false, false,
                    SimStatus.Flying, FailReason.None, false);
            }

            IReadOnlyList<TrajectorySample> samples = traj.Samples;
            int initial = samples[0].Propellant;
            TrajectorySample last = samples[samples.Count - 1];
            int exhaustion = -1;
            for (int i = 0; i < samples.Count; i++)
            {
                if (samples[i].Propellant <= 0)
                {
                    exhaustion = samples[i].Tick;
                    break;
                }
            }

            bool hasImpact = traj.FinalStatus == SimStatus.Hit;
            long impact = traj.ImpactSpeed;
            bool meets = hasImpact && impact >= minImpactSpeed;

            return new TrajectoryInsight(
                initial,
                last.Propellant,
                exhaustion,
                exhaustion >= 0,
                last.Pos,
                last.Speed,
                impact,
                minImpactSpeed,
                meets,
                hasImpact,
                traj.FinalStatus,
                traj.FailReason,
                traj.IsWin);
        }

        /// <summary>
        /// Sample remaining-propellant fractions (0..1) at evenly spaced ticks along the trajectory.
        /// Length is <paramref name="bucketCount"/>; useful for a sparkline without allocating per tick.
        /// </summary>
        public static double[] PropellantFractions(Trajectory traj, int bucketCount)
        {
            if (bucketCount <= 0) return new double[0];
            var result = new double[bucketCount];
            if (traj == null || traj.Samples.Count == 0)
            {
                return result;
            }

            int initial = traj.Samples[0].Propellant;
            int lastTick = traj.Samples[traj.Samples.Count - 1].Tick;
            if (lastTick < 0) lastTick = 0;

            int sampleIndex = 0;
            for (int b = 0; b < bucketCount; b++)
            {
                int targetTick = bucketCount == 1 ? lastTick
                    : (int)((long)b * lastTick / (bucketCount - 1));
                while (sampleIndex + 1 < traj.Samples.Count && traj.Samples[sampleIndex + 1].Tick <= targetTick)
                {
                    sampleIndex++;
                }

                int prop = traj.Samples[sampleIndex].Propellant;
                result[b] = initial <= 0 ? (prop > 0 ? 1.0 : 0.0) : prop / (double)initial;
            }

            return result;
        }
    }
}
