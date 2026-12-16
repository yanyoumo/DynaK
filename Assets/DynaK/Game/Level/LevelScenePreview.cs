using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Scene helper that draws the level on the ground plane (XZ) in the editor: wall centre lines,
    /// target, start, bounds, and an optional overlay of the baked (dilated) collision cells.
    /// Drop this on any scene object and assign a <see cref="LevelData"/>. No runtime behaviour.
    /// </summary>
    [ExecuteAlways]
    public sealed class LevelScenePreview : MonoBehaviour
    {
        public LevelData Level;

        [Tooltip("Draw the dilated collision grid as ground-plane quads. Expensive for large levels; toggle off when editing.")]
        public bool ShowCollisionGrid = true;

        [Tooltip("Also draw the undilated wall cells (darker).")]
        public bool ShowWallCells;

        [Tooltip("Lift gizmos slightly above Y=0 to avoid z-fighting with a ground mesh.")]
        public float GizmoY = 0.02f;

        public Color WallColor = new Color(0.85f, 0.55f, 0.2f, 1f);
        public Color TargetColor = new Color(0.2f, 0.85f, 0.35f, 1f);
        public Color StartColor = new Color(0.3f, 0.6f, 1f, 1f);
        public Color BoundsColor = new Color(1f, 1f, 1f, 0.35f);
        public Color BlockedCellColor = new Color(1f, 0.2f, 0.2f, 0.18f);
        public Color WallCellColor = new Color(0.1f, 0.1f, 0.1f, 0.35f);

        private void OnDrawGizmos()
        {
            if (Level == null)
            {
                return;
            }

            LevelSpec spec = Level.ToSpec();
            float y = GizmoY;

            // Bounds
            Gizmos.color = BoundsColor;
            Vector3 b0 = SimToWorld.Pos(spec.BoundsMinX, spec.BoundsMinY, y);
            Vector3 b1 = SimToWorld.Pos(spec.BoundsMaxX, spec.BoundsMinY, y);
            Vector3 b2 = SimToWorld.Pos(spec.BoundsMaxX, spec.BoundsMaxY, y);
            Vector3 b3 = SimToWorld.Pos(spec.BoundsMinX, spec.BoundsMaxY, y);
            Gizmos.DrawLine(b0, b1);
            Gizmos.DrawLine(b1, b2);
            Gizmos.DrawLine(b2, b3);
            Gizmos.DrawLine(b3, b0);

            // Walls (centre lines), extruded visually to WallHeight so multi-angle viewing reads the maze.
            Gizmos.color = WallColor;
            float top = y + (float)spec.WallHeight;
            for (int i = 0; i < spec.Walls.Count; i++)
            {
                LevelSpec.SegmentMeters s = spec.Walls[i];
                Vector3 a = SimToWorld.Pos(s.Ax, s.Ay, y);
                Vector3 b = SimToWorld.Pos(s.Bx, s.By, y);
                Gizmos.DrawLine(a, b);
                Gizmos.DrawLine(new Vector3(a.x, top, a.z), new Vector3(b.x, top, b.z));
                Gizmos.DrawLine(a, new Vector3(a.x, top, a.z));
                Gizmos.DrawLine(b, new Vector3(b.x, top, b.z));
            }

            // Target
            Gizmos.color = TargetColor;
            Vector3 tc = SimToWorld.Pos(spec.TargetX, spec.TargetY, y);
            DrawCircle(tc, (float)spec.TargetRadius, 48);
            Gizmos.DrawSphere(tc, 0.08f);

            // Start + heading arrow
            Gizmos.color = StartColor;
            Vector3 start = SimToWorld.Pos(spec.StartX, spec.StartY, y);
            Gizmos.DrawSphere(start, 0.12f);
            Vector3 dir = SimToWorld.HeadingRotationDegrees(spec.InitialHeadingDeg) * Vector3.forward;
            Gizmos.DrawRay(start, dir * 1.5f);

            if (!ShowCollisionGrid && !ShowWallCells)
            {
                return;
            }

            // Bake once for the overlay. Same path as runtime (LevelSpec → CollisionGrid).
            SimParams p = spec.BuildParams();
            CollisionGrid grid = spec.BakeGrid(p);
            if (grid.IsEmpty)
            {
                return;
            }

            float cs = (float)Fx.ToDouble(grid.CellSize, Fx.PosShift);
            Vector3 size = new Vector3(cs * 0.95f, 0.01f, cs * 0.95f);
            for (int cy = 0; cy < grid.Height; cy++)
            {
                for (int cx = 0; cx < grid.Width; cx++)
                {
                    bool wall = ShowWallCells && grid.IsWallCell(cx, cy);
                    bool blocked = ShowCollisionGrid && grid.IsBlockedCell(cx, cy);
                    if (!wall && !blocked)
                    {
                        continue;
                    }

                    double mx = Fx.ToDouble(grid.OriginX + cx * grid.CellSize, Fx.PosShift) + cs * 0.5;
                    double my = Fx.ToDouble(grid.OriginY + cy * grid.CellSize, Fx.PosShift) + cs * 0.5;
                    Vector3 center = SimToWorld.Pos(mx, my, y);
                    Gizmos.color = wall ? WallCellColor : BlockedCellColor;
                    Gizmos.DrawCube(center, size);
                }
            }
        }

        private static void DrawCircle(Vector3 center, float radius, int segments)
        {
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                Vector3 next = center + new Vector3(Mathf.Cos(a) * radius, 0f, Mathf.Sin(a) * radius);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
