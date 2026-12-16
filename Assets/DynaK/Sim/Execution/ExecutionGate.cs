namespace DynaK.Sim
{
    /// <summary>
    /// Outcome of preparing an execution run from a planning preview.
    /// When <see cref="ConsistencyOk"/> is false, preview and re-run hashes diverged (should never happen
    /// if both call <see cref="Simulator.Run"/> with the same inputs).
    /// </summary>
    public readonly struct ExecutionOutcome
    {
        public readonly Trajectory Trajectory;
        public readonly ulong PreviewHash;
        public readonly ulong ExecutionHash;
        public readonly bool ConsistencyOk;
        public readonly bool ReusedPreview;

        public ExecutionOutcome(
            Trajectory trajectory,
            ulong previewHash,
            ulong executionHash,
            bool consistencyOk,
            bool reusedPreview)
        {
            Trajectory = trajectory;
            PreviewHash = previewHash;
            ExecutionHash = executionHash;
            ConsistencyOk = consistencyOk;
            ReusedPreview = reusedPreview;
        }

        public bool IsWin
        {
            get { return Trajectory != null && Trajectory.IsWin; }
        }

        public SimStatus FinalStatus
        {
            get { return Trajectory != null ? Trajectory.FinalStatus : SimStatus.Flying; }
        }

        public FailReason FailReason
        {
            get { return Trajectory != null ? Trajectory.FailReason : FailReason.None; }
        }

        public long ImpactSpeed
        {
            get { return Trajectory != null ? Trajectory.ImpactSpeed : 0; }
        }

        public int TickCount
        {
            get { return Trajectory != null ? Trajectory.TickCount : 0; }
        }
    }

    /// <summary>
    /// Pure helper that prepares the trajectory used for Executing, optionally re-running the simulator
    /// and asserting bit-identical hashes with the planning preview (plan §2.7 / §4.6).
    /// </summary>
    public static class ExecutionGate
    {
        /// <summary>
        /// Prepare execution. When <paramref name="verifyConsistency"/> is true, re-runs
        /// <see cref="Simulator.Run"/> and compares hashes with <paramref name="preview"/>.
        /// On mismatch, still returns the fresh run (so playback matches the true rules) and sets
        /// <see cref="ExecutionOutcome.ConsistencyOk"/> to false.
        /// When verification is off, reuses the preview trajectory without a second run.
        /// </summary>
        public static ExecutionOutcome Prepare(
            Trajectory preview,
            in SimState initial,
            Plan plan,
            SimLevel level,
            bool verifyConsistency)
        {
            if (preview == null)
            {
                Trajectory empty = Simulator.Run(initial, plan ?? Plan.Empty, level);
                ulong h = empty.Hash;
                return new ExecutionOutcome(empty, h, h, true, reusedPreview: false);
            }

            ulong previewHash = preview.Hash;
            if (!verifyConsistency)
            {
                return new ExecutionOutcome(preview, previewHash, previewHash, true, reusedPreview: true);
            }

            Trajectory execution = Simulator.Run(initial, plan ?? Plan.Empty, level);
            ulong executionHash = execution.Hash;
            bool ok = previewHash == executionHash;
            return new ExecutionOutcome(execution, previewHash, executionHash, ok, reusedPreview: false);
        }

        /// <summary>Short English label for result UI / tests.</summary>
        public static string DescribeOutcome(in ExecutionOutcome outcome)
        {
            if (outcome.Trajectory == null) return "No trajectory";
            if (outcome.IsWin) return "Win";
            switch (outcome.FinalStatus)
            {
                case SimStatus.Hit:
                    return outcome.FailReason == FailReason.HitTooSlow ? "Hit too slow" : "Hit";
                case SimStatus.Crashed:
                    return "Crashed into wall";
                case SimStatus.OutOfBounds:
                    return "Out of bounds";
                case SimStatus.Timeout:
                    return "Timeout";
                default:
                    return outcome.FinalStatus.ToString();
            }
        }

        public static string DescribeFailReason(FailReason reason)
        {
            switch (reason)
            {
                case FailReason.None: return "None";
                case FailReason.Crashed: return "Crashed";
                case FailReason.HitTooSlow: return "HitTooSlow";
                case FailReason.OutOfBounds: return "OutOfBounds";
                case FailReason.Timeout: return "Timeout";
                default: return reason.ToString();
            }
        }
    }
}
