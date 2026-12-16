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
    }

    public sealed class Trajectory
    {
        public readonly List<TrajectorySample> Samples = new List<TrajectorySample>();
        public SimStatus FinalStatus;
    }
}
