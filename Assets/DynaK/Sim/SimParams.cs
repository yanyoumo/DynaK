namespace DynaK.Sim
{
    /// <summary>
    /// Integer-only simulation constants. Units are fixed by <see cref="Fx"/>: positions 1/2^16 m, speeds 1/2^12 m/s,
    /// masses 1/2^20 kg, forces 1/2^16 N, mass flow 1/2^20 kg/s. Treat instances as immutable once a run starts.
    /// </summary>
    public sealed class SimParams
    {
        /// <summary>Fixed tick rate; dt = 1 / TicksPerSecond.</summary>
        public int TicksPerSecond;

        public int MaxTicks;

        /// <summary>Collision grid cell edge (position units). Used from M2.</summary>
        public long CellSize;

        public long DryMass;
        public long PropellantMass0;
        public long MaxThrust;
        public long MassFlowAtMax;
        public long MaxLateralForce;

        /// <summary>Minimum effective speed used for turn-rate computation; must be &gt; 0.</summary>
        public long TurnSpeedFloor;

        /// <summary>Missile collision radius (position units). Used from M2.</summary>
        public long MissileRadius;

        /// <summary>Minimum speed at impact for a win (speed units). Used from M2.</summary>
        public long MinImpactSpeed;

        public Fx2 BoundsMin;
        public Fx2 BoundsMax;

        public static SimParams CreateDefault()
        {
            const int tps = 120;
            return new SimParams
            {
                TicksPerSecond = tps,
                MaxTicks = 60 * tps,
                CellSize = 3277,                  // 0.05 m
                DryMass = 1L << 20,               // 1.0 kg
                PropellantMass0 = 419430,         // 0.4 kg
                MaxThrust = 25L << 16,            // 25 N
                MassFlowAtMax = 83886,            // 0.08 kg/s
                MaxLateralForce = 40L << 16,      // 40 N
                TurnSpeedFloor = 2L << 12,        // 2 m/s
                MissileRadius = 9830,             // 0.15 m
                MinImpactSpeed = 8L << 12,        // 8 m/s
                BoundsMin = new Fx2(-200L << 16, -200L << 16),
                BoundsMax = new Fx2(200L << 16, 200L << 16),
            };
        }

        public SimParams Clone()
        {
            return (SimParams)MemberwiseClone();
        }

        public void Validate()
        {
            if (TicksPerSecond <= 0) throw new System.ArgumentException("TicksPerSecond must be > 0");
            if (MaxTicks <= 0) throw new System.ArgumentException("MaxTicks must be > 0");
            if (CellSize <= 0) throw new System.ArgumentException("CellSize must be > 0");
            if (MissileRadius < 0) throw new System.ArgumentException("MissileRadius must be >= 0");
            if (DryMass <= 0) throw new System.ArgumentException("DryMass must be > 0");
            if (PropellantMass0 < 0) throw new System.ArgumentException("PropellantMass0 must be >= 0");
            if (TurnSpeedFloor <= 0) throw new System.ArgumentException("TurnSpeedFloor must be > 0");
            if (MassFlowAtMax < 0 || MaxThrust < 0 || MaxLateralForce < 0)
            {
                throw new System.ArgumentException("Thrust, mass flow and lateral force must be >= 0");
            }
        }
    }
}
