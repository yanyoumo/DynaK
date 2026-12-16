using System.Collections.Generic;
using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Builds a visual extruded-wall mesh + ground from level centre-line segments.
    /// Purely presentational: collision still comes from <see cref="CollisionGrid"/>.
    /// Wall footprints follow the same centre lines the baker rasterises.
    /// </summary>
    public static class MazeMeshBuilder
    {
        public const float DefaultWallThickness = 0.08f;

        public static Mesh BuildWalls(IReadOnlyList<LevelSpec.SegmentMeters> walls, float height, float thickness = DefaultWallThickness)
        {
            var verts = new List<Vector3>(walls.Count * 8);
            var norms = new List<Vector3>(walls.Count * 8);
            var uvs = new List<Vector2>(walls.Count * 8);
            var tris = new List<int>(walls.Count * 36);

            for (int i = 0; i < walls.Count; i++)
            {
                LevelSpec.SegmentMeters s = walls[i];
                Vector3 a = SimToWorld.Pos(s.Ax, s.Ay, 0f);
                Vector3 b = SimToWorld.Pos(s.Bx, s.By, 0f);
                Vector3 dir = b - a;
                float len = dir.magnitude;
                if (len < 1e-5f)
                {
                    continue;
                }

                dir /= len;
                Vector3 right = Vector3.Cross(Vector3.up, dir).normalized * (thickness * 0.5f);
                Vector3 up = Vector3.up * height;

                Vector3 a0 = a - right;
                Vector3 a1 = a + right;
                Vector3 b0 = b - right;
                Vector3 b1 = b + right;
                Vector3 a0t = a0 + up, a1t = a1 + up, b0t = b0 + up, b1t = b1 + up;

                int baseIndex = verts.Count;
                // bottom: a0 a1 b1 b0 ; top: a0t a1t b1t b0t
                AddQuad(verts, norms, uvs, tris, a0, a1, a1t, a0t, -dir);           // start cap
                AddQuad(verts, norms, uvs, tris, b1, b0, b0t, b1t, dir);            // end cap
                AddQuad(verts, norms, uvs, tris, a0, a0t, b0t, b0, -right.normalized); // left
                AddQuad(verts, norms, uvs, tris, a1, b1, b1t, a1t, right.normalized);  // right
                AddQuad(verts, norms, uvs, tris, a0t, a1t, b1t, b0t, Vector3.up);    // top
                // skip bottom face (sits on ground)
                _ = baseIndex;
            }

            var mesh = new Mesh { name = "DynaK.Walls" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        public static Mesh BuildGround(double minX, double minY, double maxX, double maxY, float y = 0f)
        {
            Vector3 a = SimToWorld.Pos(minX, minY, y);
            Vector3 b = SimToWorld.Pos(maxX, minY, y);
            Vector3 c = SimToWorld.Pos(maxX, maxY, y);
            Vector3 d = SimToWorld.Pos(minX, maxY, y);
            var mesh = new Mesh
            {
                name = "DynaK.Ground",
                vertices = new[] { a, b, c, d },
                normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up },
                uv = new[] { new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1) },
                triangles = new[] { 0, 2, 1, 0, 3, 2 },
            };
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Flat quads for blocked (dilated) cells — debug "所见即所撞" overlay.</summary>
        public static Mesh BuildCollisionOverlay(CollisionGrid grid, bool wallsOnly, float y = 0.03f)
        {
            if (grid == null || grid.IsEmpty)
            {
                return new Mesh { name = "DynaK.CollisionEmpty" };
            }

            float cs = (float)Fx.ToDouble(grid.CellSize, Fx.PosShift);
            var verts = new List<Vector3>();
            var norms = new List<Vector3>();
            var uvs = new List<Vector2>();
            var tris = new List<int>();

            for (int cy = 0; cy < grid.Height; cy++)
            {
                for (int cx = 0; cx < grid.Width; cx++)
                {
                    bool mark = wallsOnly ? grid.IsWallCell(cx, cy) : grid.IsBlockedCell(cx, cy);
                    if (!mark) continue;

                    double mx0 = Fx.ToDouble(grid.OriginX + cx * grid.CellSize, Fx.PosShift);
                    double my0 = Fx.ToDouble(grid.OriginY + cy * grid.CellSize, Fx.PosShift);
                    Vector3 a = SimToWorld.Pos(mx0, my0, y);
                    Vector3 b = SimToWorld.Pos(mx0 + cs, my0, y);
                    Vector3 c = SimToWorld.Pos(mx0 + cs, my0 + cs, y);
                    Vector3 d = SimToWorld.Pos(mx0, my0 + cs, y);
                    AddQuad(verts, norms, uvs, tris, a, b, c, d, Vector3.up);
                }
            }

            var mesh = new Mesh { name = wallsOnly ? "DynaK.WallCells" : "DynaK.BlockedCells" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        private static void AddQuad(
            List<Vector3> verts, List<Vector3> norms, List<Vector2> uvs, List<int> tris,
            Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 n)
        {
            int i = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            norms.Add(n); norms.Add(n); norms.Add(n); norms.Add(n);
            uvs.Add(new Vector2(0, 0)); uvs.Add(new Vector2(1, 0)); uvs.Add(new Vector2(1, 1)); uvs.Add(new Vector2(0, 1));
            tris.Add(i); tris.Add(i + 2); tris.Add(i + 1);
            tris.Add(i); tris.Add(i + 3); tris.Add(i + 2);
        }
    }
}
