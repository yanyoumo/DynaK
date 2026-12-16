using System.Collections.Generic;

namespace DynaK.Sim
{
    /// <summary>State at the start of <see cref="Tick"/> plus the controls applied while leaving it.</summary>
    public readonly struct TrajectorySample
    {
        public readonly int Tick;
        public readonly Fx2 Pos;
        public readonly uint Heading;
        public readonly long Speed;
        public readonly int Propellant;
        public readonly int Throttle;
        public readonly int Lateral;

        public TrajectorySample(in SimState s, in ControlSample c)
        {
            Tick = s.Tick;
            Pos = s.Pos;
            Heading = s.Heading;
            Speed = s.Speed;
            Propellant = s.Propellant;
            Throttle = c.Throttle;
            Lateral = c.Lateral;
        }

        public ulong MixInto(ulong h)
        {
            h = Fnv64.Mix(h, Tick);
            h = Fnv64.Mix(h, Pos.X);
            h = Fnv64.Mix(h, Pos.Y);
            h = Fnv64.Mix(h, Heading);
            h = Fnv64.Mix(h, Speed);
            h = Fnv64.Mix(h, Propellant);
            h = Fnv64.Mix(h, Throttle);
            h = Fnv64.Mix(h, Lateral);
            return h;
        }
    }

    /// <summary>
    /// Every tick of a run, from the initial state to the first non-Flying state (inclusive), plus the outcome.
    /// <see cref="Hash"/> covers all samples and the outcome; equal hashes mean bit-identical runs.
    /// </summary>
    public sealed class Trajectory
    {
        public readonly List<TrajectorySample> Samples;

        public SimStatus FinalStatus;
        public FailReason FailReason;

        /// <summary>Speed when the target was entered; 0 unless <see cref="FinalStatus"/> is Hit.</summary>
        public long ImpactSpeed;

        public SimState FinalState;

        private ulong _hash;
        private bool _hashed;

        public Trajectory()
        {
            Samples = new List<TrajectorySample>();
        }

        public Trajectory(int capacity)
        {
            Samples = new List<TrajectorySample>(capacity);
        }

        /// <summary>The target was hit at or above the minimum impact speed.</summary>
        public bool IsWin
        {
            get { return FinalStatus == SimStatus.Hit && FailReason == FailReason.None; }
        }

        public int TickCount
        {
            get { return Samples.Count == 0 ? 0 : Samples[Samples.Count - 1].Tick; }
        }

        /// <summary>
        /// Hash of all samples and the outcome, computed on first access and cached (planning previews that never
        /// compare hashes pay nothing). Do not modify <see cref="Samples"/> after reading it; use <see cref="ComputeHash"/>.
        /// </summary>
        public ulong Hash
        {
            get
            {
                if (!_hashed)
                {
                    _hash = ComputeHash();
                    _hashed = true;
                }

                return _hash;
            }
        }

        internal void Complete(in SimState final)
        {
            FinalState = final;
            FinalStatus = final.Status;
            FailReason = final.FailReason;
            ImpactSpeed = final.Status == SimStatus.Hit ? final.ImpactSpeed : 0;
            _hashed = false;
        }

        public ulong ComputeHash()
        {
            ulong h = Fnv64.Offset;
            h = Fnv64.Mix(h, Samples.Count);
            for (int i = 0; i < Samples.Count; i++)
            {
                h = Samples[i].MixInto(h);
            }

            h = Fnv64.Mix(h, (int)FinalStatus);
            h = Fnv64.Mix(h, (int)FailReason);
            h = Fnv64.Mix(h, ImpactSpeed);
            return h;
        }
    }

    /// <summary>Hash of a single <see cref="SimState"/>, for step-by-step comparison.</summary>
    public static class StateHash
    {
        public static ulong Of(in SimState s)
        {
            ulong h = Fnv64.Offset;
            h = Fnv64.Mix(h, s.Tick);
            h = Fnv64.Mix(h, s.Pos.X);
            h = Fnv64.Mix(h, s.Pos.Y);
            h = Fnv64.Mix(h, s.Heading);
            h = Fnv64.Mix(h, s.Speed);
            h = Fnv64.Mix(h, s.Propellant);
            h = Fnv64.Mix(h, (int)s.Status);
            h = Fnv64.Mix(h, s.ImpactSpeed);
            h = Fnv64.Mix(h, (int)s.FailReason);
            return h;
        }
    }
}
