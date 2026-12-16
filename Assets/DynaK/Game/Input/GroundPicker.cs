using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Screen ray → ground plane (Y = <see cref="GroundY"/>) → simulation (x, y).
    /// Used for world-space picking; does not talk to Physics colliders for gameplay.
    /// </summary>
    public static class GroundPicker
    {
        public static bool TryPick(Camera cam, Vector3 screenPos, out Fx2 sim, float groundY = SimToWorld.DefaultGroundY)
        {
            sim = default(Fx2);
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(screenPos);
            var plane = new Plane(Vector3.up, new Vector3(0f, groundY, 0f));
            float enter;
            if (!plane.Raycast(ray, out enter)) return false;
            Vector3 world = ray.GetPoint(enter);
            sim = SimToWorld.ToSim(world);
            return true;
        }

        public static bool TryPickMeters(Camera cam, Vector3 screenPos, out double x, out double y, float groundY = SimToWorld.DefaultGroundY)
        {
            x = y = 0;
            Fx2 sim;
            if (!TryPick(cam, screenPos, out sim, groundY)) return false;
            x = Fx.ToDouble(sim.X, Fx.PosShift);
            y = Fx.ToDouble(sim.Y, Fx.PosShift);
            return true;
        }
    }
}
