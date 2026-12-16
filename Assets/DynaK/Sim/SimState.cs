namespace DynaK.Sim
{
    public struct SimState
    {
        public int Tick;
        public Fx2 Pos;

        /// <summary>BAM heading; also the direction of the velocity.</summary>
        public uint Heading;

        /// <summary>Speed scalar, &gt;= 0, units 1/2^12 m/s.</summary>
        public long Speed;

        /// <summary>Remaining propellant, units 1/2^20 kg, &gt;= 0.</summary>
        public int Propellant;

        public SimStatus Status;

        /// <summary>Speed at the moment the target was entered; meaningful when <see cref="Status"/> is Hit.</summary>
        public long ImpactSpeed;

        /// <summary>None while flying and after a winning hit.</summary>
        public FailReason FailReason;

        public static SimState CreateInitial(SimParams p, Fx2 pos, uint heading, long speed)
        {
            return new SimState
            {
                Tick = 0,
                Pos = pos,
                Heading = heading,
                Speed = speed,
                Propellant = (int)p.PropellantMass0,
                Status = SimStatus.Flying,
            };
        }
    }
}
