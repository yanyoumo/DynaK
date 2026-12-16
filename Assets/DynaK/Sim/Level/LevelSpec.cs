using System;
using System.Collections.Generic;

namespace DynaK.Sim
{
    /// <summary>
    /// Engine-free level authoring data. Coordinates are metres; angles are degrees counter-clockwise from +x.
    /// Convert with <see cref="Build"/> to get a <see cref="SimLevel"/> and initial <see cref="SimState"/>.
    /// Visual-only fields (wall height, camera framing) are kept here so JSON round-trips them, but they never enter
    /// <see cref="SimLevel"/>.
    /// </summary>
    public sealed class LevelSpec
    {
        public string Id = "";
        public string DisplayName = "";

        public double StartX;
        public double StartY;
        public double InitialHeadingDeg;
        public double InitialSpeed;

        public double TargetX;
        public double TargetY;
        public double TargetRadius = 0.75;

        public double BoundsMinX = -30;
        public double BoundsMinY = -30;
        public double BoundsMaxX = 30;
        public double BoundsMaxY = 30;

        public readonly List<SegmentMeters> Walls = new List<SegmentMeters>();

        /// <summary>Optional overrides applied on top of <see cref="SimParams.CreateDefault"/>. Null means "use default".</summary>
        public ParamsOverride Params;

        public int SuggestedMaxNodes = 32;
        public double MaxPlanDuration = 60;

        public double PreviewCamMinX = -30;
        public double PreviewCamMinY = -30;
        public double PreviewCamMaxX = 30;
        public double PreviewCamMaxY = 30;
        public double PreviewCamDistance = 40;
        public double PreviewCamPitchDeg = 55;
        public double PreviewCamYawDeg = 45;

        /// <summary>Visual wall extrusion height in metres. Not used by the simulator.</summary>
        public double WallHeight = 1.5;

        public struct SegmentMeters
        {
            public double Ax, Ay, Bx, By;

            public SegmentMeters(double ax, double ay, double bx, double by)
            {
                Ax = ax;
                Ay = ay;
                Bx = bx;
                By = by;
            }
        }

        /// <summary>Partial <see cref="SimParams"/> overrides. Only fields with <c>Has*</c> set are applied.</summary>
        public sealed class ParamsOverride
        {
            public bool HasTicksPerSecond;
            public int TicksPerSecond;
            public bool HasMaxTicks;
            public int MaxTicks;
            public bool HasCellSize;
            public double CellSize;
            public bool HasDryMass;
            public double DryMass;
            public bool HasPropellantMass0;
            public double PropellantMass0;
            public bool HasMaxThrust;
            public double MaxThrust;
            public bool HasMassFlowAtMax;
            public double MassFlowAtMax;
            public bool HasMaxLateralForce;
            public double MaxLateralForce;
            public bool HasTurnSpeedFloor;
            public double TurnSpeedFloor;
            public bool HasMissileRadius;
            public double MissileRadius;
            public bool HasMinImpactSpeed;
            public double MinImpactSpeed;

            public void Apply(SimParams p)
            {
                if (HasTicksPerSecond) p.TicksPerSecond = TicksPerSecond;
                if (HasMaxTicks) p.MaxTicks = MaxTicks;
                if (HasCellSize) p.CellSize = Fx.FromDouble(CellSize, Fx.PosShift);
                if (HasDryMass) p.DryMass = Fx.FromDouble(DryMass, Fx.MassShift);
                if (HasPropellantMass0) p.PropellantMass0 = Fx.FromDouble(PropellantMass0, Fx.MassShift);
                if (HasMaxThrust) p.MaxThrust = Fx.FromDouble(MaxThrust, Fx.ForceShift);
                if (HasMassFlowAtMax) p.MassFlowAtMax = Fx.FromDouble(MassFlowAtMax, Fx.MassShift);
                if (HasMaxLateralForce) p.MaxLateralForce = Fx.FromDouble(MaxLateralForce, Fx.ForceShift);
                if (HasTurnSpeedFloor) p.TurnSpeedFloor = Fx.FromDouble(TurnSpeedFloor, Fx.SpeedShift);
                if (HasMissileRadius) p.MissileRadius = Fx.FromDouble(MissileRadius, Fx.PosShift);
                if (HasMinImpactSpeed) p.MinImpactSpeed = Fx.FromDouble(MinImpactSpeed, Fx.SpeedShift);
            }
        }

        public SimParams BuildParams()
        {
            SimParams p = SimParams.CreateDefault();
            p.BoundsMin = new Fx2(Pos(BoundsMinX), Pos(BoundsMinY));
            p.BoundsMax = new Fx2(Pos(BoundsMaxX), Pos(BoundsMaxY));
            if (Params != null)
            {
                Params.Apply(p);
            }

            p.Validate();
            return p;
        }

        public CollisionGrid BakeGrid(SimParams p)
        {
            if (Walls.Count == 0)
            {
                return CollisionGrid.Empty;
            }

            var segs = new Segment[Walls.Count];
            for (int i = 0; i < Walls.Count; i++)
            {
                SegmentMeters w = Walls[i];
                segs[i] = new Segment(Pos(w.Ax), Pos(w.Ay), Pos(w.Bx), Pos(w.By));
            }

            return CollisionGrid.Bake(segs, p.BoundsMin, p.BoundsMax, p.CellSize, p.MissileRadius);
        }

        public SimLevel BuildSimLevel()
        {
            SimParams p = BuildParams();
            CollisionGrid grid = BakeGrid(p);
            if (TargetRadius <= 0)
            {
                throw new ArgumentException("TargetRadius must be > 0");
            }

            return new SimLevel(p, grid, new Fx2(Pos(TargetX), Pos(TargetY)), Pos(TargetRadius));
        }

        public SimState CreateInitialState(SimParams p)
        {
            return SimState.CreateInitial(
                p,
                new Fx2(Pos(StartX), Pos(StartY)),
                Bam.FromDegrees((int)Math.Round(InitialHeadingDeg, MidpointRounding.AwayFromZero)),
                Fx.FromDouble(InitialSpeed, Fx.SpeedShift));
        }

        /// <summary>Bake the level and its matching initial state in one call.</summary>
        public BuiltLevel Build()
        {
            SimLevel level = BuildSimLevel();
            return new BuiltLevel(this, level, CreateInitialState(level.Params));
        }

        private static long Pos(double meters)
        {
            return Fx.FromDouble(meters, Fx.PosShift);
        }
    }

    /// <summary>Result of <see cref="LevelSpec.Build"/>.</summary>
    public sealed class BuiltLevel
    {
        public readonly LevelSpec Spec;
        public readonly SimLevel Level;
        public readonly SimState Initial;

        public BuiltLevel(LevelSpec spec, SimLevel level, SimState initial)
        {
            Spec = spec;
            Level = level;
            Initial = initial;
        }
    }
}
