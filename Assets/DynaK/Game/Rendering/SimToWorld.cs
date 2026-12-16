using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Sole simulation ↔ Unity world mapping. Simulation (x, y) metres land on the ground plane as world (x, groundY, y);
    /// simulation heading (counter-clockwise from +x) becomes a yaw around world Y (Unity left-handed, so the sign flips).
    /// All Game/UI code must go through this type — do not invent a second mapping.
    /// </summary>
    public static class SimToWorld
    {
        public const float DefaultGroundY = 0f;

        public static Vector3 Pos(Fx2 sim, float groundY = DefaultGroundY)
        {
            return new Vector3((float)Fx.ToDouble(sim.X, Fx.PosShift), groundY, (float)Fx.ToDouble(sim.Y, Fx.PosShift));
        }

        public static Vector3 Pos(double simX, double simY, float groundY = DefaultGroundY)
        {
            return new Vector3((float)simX, groundY, (float)simY);
        }

        public static Fx2 ToSim(Vector3 world)
        {
            return new Fx2(Fx.FromDouble(world.x, Fx.PosShift), Fx.FromDouble(world.z, Fx.PosShift));
        }

        /// <summary>World yaw (degrees) for a BAM heading. Matches Unity's left-handed Y-up convention.</summary>
        public static float HeadingYawDegrees(uint bam)
        {
            return (float)(-Bam.ToRadians(bam) * Mathf.Rad2Deg);
        }

        public static Quaternion HeadingRotation(uint bam)
        {
            return Quaternion.Euler(0f, HeadingYawDegrees(bam), 0f);
        }

        public static Quaternion HeadingRotationDegrees(double headingDeg)
        {
            return Quaternion.Euler(0f, (float)(-headingDeg), 0f);
        }
    }
}
