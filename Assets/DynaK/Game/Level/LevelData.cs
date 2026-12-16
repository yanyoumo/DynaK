using System;
using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Unity-authored level. Convert to engine-free <see cref="LevelSpec"/> / <see cref="SimLevel"/> via
    /// <see cref="ToSpec"/> / <see cref="Build"/>. Visual fields never enter the simulator.
    /// </summary>
    [CreateAssetMenu(fileName = "Level", menuName = "DynaK/Level Data", order = 0)]
    public sealed class LevelData : ScriptableObject
    {
        [Header("Identity")]
        public string Id = "level";
        public string DisplayName = "Level";

        [Header("Start")]
        public Vector2 StartPos;
        [Tooltip("Degrees counter-clockwise from +X (simulation).")]
        public float InitialHeadingDeg;
        public float InitialSpeed;

        [Header("Target")]
        public Vector2 TargetCenter = new Vector2(20f, 8f);
        public float TargetRadius = 0.75f;

        [Header("Bounds (simulation metres)")]
        public Vector2 BoundsMin = new Vector2(-30f, -30f);
        public Vector2 BoundsMax = new Vector2(30f, 30f);

        [Header("Walls (simulation metres, centre lines)")]
        public WallSegment[] Walls = Array.Empty<WallSegment>();

        [Header("Param overrides (optional)")]
        public bool OverrideMinImpactSpeed;
        public float MinImpactSpeed = 8f;
        public bool OverrideMissileRadius;
        public float MissileRadius = 0.15f;
        public bool OverrideCellSize;
        public float CellSize = 0.05f;
        public bool OverrideMaxTicks;
        public int MaxTicks = 7200;
        public bool OverridePropellantMass0;
        public float PropellantMass0 = 0.4f;

        [Header("Plan limits")]
        public int SuggestedMaxNodes = 32;
        public float MaxPlanDuration = 60f;

        [Header("Preview camera (simulation metres on ground plane)")]
        public Vector2 PreviewCamMin = new Vector2(-30f, -30f);
        public Vector2 PreviewCamMax = new Vector2(30f, 30f);
        public float PreviewCamDistance = 40f;
        public float PreviewCamPitchDeg = 55f;
        public float PreviewCamYawDeg = 45f;

        [Header("Visual only")]
        [Tooltip("Wall extrusion height in metres. Not used by DynaK.Sim.")]
        public float WallHeight = 1.5f;

        [Serializable]
        public struct WallSegment
        {
            public Vector2 A;
            public Vector2 B;

            public WallSegment(Vector2 a, Vector2 b)
            {
                A = a;
                B = b;
            }
        }

        public LevelSpec ToSpec()
        {
            var spec = new LevelSpec
            {
                Id = Id ?? "",
                DisplayName = DisplayName ?? "",
                StartX = StartPos.x,
                StartY = StartPos.y,
                InitialHeadingDeg = InitialHeadingDeg,
                InitialSpeed = InitialSpeed,
                TargetX = TargetCenter.x,
                TargetY = TargetCenter.y,
                TargetRadius = TargetRadius,
                BoundsMinX = BoundsMin.x,
                BoundsMinY = BoundsMin.y,
                BoundsMaxX = BoundsMax.x,
                BoundsMaxY = BoundsMax.y,
                SuggestedMaxNodes = SuggestedMaxNodes,
                MaxPlanDuration = MaxPlanDuration,
                PreviewCamMinX = PreviewCamMin.x,
                PreviewCamMinY = PreviewCamMin.y,
                PreviewCamMaxX = PreviewCamMax.x,
                PreviewCamMaxY = PreviewCamMax.y,
                PreviewCamDistance = PreviewCamDistance,
                PreviewCamPitchDeg = PreviewCamPitchDeg,
                PreviewCamYawDeg = PreviewCamYawDeg,
                WallHeight = WallHeight,
            };

            if (Walls != null)
            {
                for (int i = 0; i < Walls.Length; i++)
                {
                    WallSegment w = Walls[i];
                    spec.Walls.Add(new LevelSpec.SegmentMeters(w.A.x, w.A.y, w.B.x, w.B.y));
                }
            }

            if (OverrideMinImpactSpeed || OverrideMissileRadius || OverrideCellSize || OverrideMaxTicks || OverridePropellantMass0)
            {
                var o = new LevelSpec.ParamsOverride();
                if (OverrideMinImpactSpeed)
                {
                    o.HasMinImpactSpeed = true;
                    o.MinImpactSpeed = MinImpactSpeed;
                }

                if (OverrideMissileRadius)
                {
                    o.HasMissileRadius = true;
                    o.MissileRadius = MissileRadius;
                }

                if (OverrideCellSize)
                {
                    o.HasCellSize = true;
                    o.CellSize = CellSize;
                }

                if (OverrideMaxTicks)
                {
                    o.HasMaxTicks = true;
                    o.MaxTicks = MaxTicks;
                }

                if (OverridePropellantMass0)
                {
                    o.HasPropellantMass0 = true;
                    o.PropellantMass0 = PropellantMass0;
                }

                spec.Params = o;
            }

            return spec;
        }

        public void ApplySpec(LevelSpec spec)
        {
            if (spec == null) throw new ArgumentNullException("spec");
            Id = spec.Id;
            DisplayName = spec.DisplayName;
            StartPos = new Vector2((float)spec.StartX, (float)spec.StartY);
            InitialHeadingDeg = (float)spec.InitialHeadingDeg;
            InitialSpeed = (float)spec.InitialSpeed;
            TargetCenter = new Vector2((float)spec.TargetX, (float)spec.TargetY);
            TargetRadius = (float)spec.TargetRadius;
            BoundsMin = new Vector2((float)spec.BoundsMinX, (float)spec.BoundsMinY);
            BoundsMax = new Vector2((float)spec.BoundsMaxX, (float)spec.BoundsMaxY);
            SuggestedMaxNodes = spec.SuggestedMaxNodes;
            MaxPlanDuration = (float)spec.MaxPlanDuration;
            PreviewCamMin = new Vector2((float)spec.PreviewCamMinX, (float)spec.PreviewCamMinY);
            PreviewCamMax = new Vector2((float)spec.PreviewCamMaxX, (float)spec.PreviewCamMaxY);
            PreviewCamDistance = (float)spec.PreviewCamDistance;
            PreviewCamPitchDeg = (float)spec.PreviewCamPitchDeg;
            PreviewCamYawDeg = (float)spec.PreviewCamYawDeg;
            WallHeight = (float)spec.WallHeight;

            Walls = new WallSegment[spec.Walls.Count];
            for (int i = 0; i < spec.Walls.Count; i++)
            {
                LevelSpec.SegmentMeters s = spec.Walls[i];
                Walls[i] = new WallSegment(new Vector2((float)s.Ax, (float)s.Ay), new Vector2((float)s.Bx, (float)s.By));
            }

            OverrideMinImpactSpeed = OverrideMissileRadius = OverrideCellSize = OverrideMaxTicks = OverridePropellantMass0 = false;
            if (spec.Params != null)
            {
                LevelSpec.ParamsOverride o = spec.Params;
                if (o.HasMinImpactSpeed)
                {
                    OverrideMinImpactSpeed = true;
                    MinImpactSpeed = (float)o.MinImpactSpeed;
                }

                if (o.HasMissileRadius)
                {
                    OverrideMissileRadius = true;
                    MissileRadius = (float)o.MissileRadius;
                }

                if (o.HasCellSize)
                {
                    OverrideCellSize = true;
                    CellSize = (float)o.CellSize;
                }

                if (o.HasMaxTicks)
                {
                    OverrideMaxTicks = true;
                    MaxTicks = o.MaxTicks;
                }

                if (o.HasPropellantMass0)
                {
                    OverridePropellantMass0 = true;
                    PropellantMass0 = (float)o.PropellantMass0;
                }
            }
        }

        public BuiltLevel Build()
        {
            return ToSpec().Build();
        }

        public string ToJson(bool pretty = true)
        {
            return LevelSpecJson.ToJson(ToSpec(), pretty);
        }

        public void ApplyJson(string json)
        {
            ApplySpec(LevelSpecJson.Parse(json));
        }
    }
}
