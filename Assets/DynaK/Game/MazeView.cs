using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>Renders maze walls + ground (+ optional collision overlay) from a <see cref="LevelSpec"/>.</summary>
    [ExecuteAlways]
    public sealed class MazeView : MonoBehaviour
    {
        public Transform WallsRoot;
        public Transform GroundRoot;
        public Transform OverlayRoot;

        public Material WallMaterial;
        public Material GroundMaterial;
        public Material BlockedOverlayMaterial;
        public Material WallCellOverlayMaterial;

        public bool ShowBlockedOverlay;
        public bool ShowWallCellOverlay;
        public float WallThickness = MazeMeshBuilder.DefaultWallThickness;

        private MeshFilter _wallsFilter;
        private MeshFilter _groundFilter;
        private MeshFilter _blockedFilter;
        private MeshFilter _wallCellFilter;
        private string _builtKey;

        public void Build(LevelSpec spec, CollisionGrid grid)
        {
            if (spec == null) return;
            EnsureChildren();

            string key = spec.Id + "|" + spec.Walls.Count + "|" + spec.WallHeight + "|" + WallThickness
                + "|" + (grid == null ? 0 : grid.Hash()) + "|" + ShowBlockedOverlay + "|" + ShowWallCellOverlay;
            if (key == _builtKey && Application.isPlaying)
            {
                return;
            }

            _builtKey = key;

            Mesh walls = MazeMeshBuilder.BuildWalls(spec.Walls, (float)spec.WallHeight, WallThickness);
            AssignMesh(_wallsFilter, walls, WallMaterial ?? DefaultMat(new Color(0.75f, 0.55f, 0.3f)));

            Mesh ground = MazeMeshBuilder.BuildGround(spec.BoundsMinX, spec.BoundsMinY, spec.BoundsMaxX, spec.BoundsMaxY, 0f);
            AssignMesh(_groundFilter, ground, GroundMaterial ?? DefaultMat(new Color(0.22f, 0.24f, 0.26f)));

            if (ShowBlockedOverlay && grid != null && !grid.IsEmpty)
            {
                OverlayRoot.gameObject.SetActive(true);
                AssignMesh(_blockedFilter, MazeMeshBuilder.BuildCollisionOverlay(grid, wallsOnly: false),
                    BlockedOverlayMaterial ?? DefaultMat(new Color(1f, 0.25f, 0.2f, 0.35f), transparent: true));
            }
            else if (_blockedFilter != null)
            {
                _blockedFilter.sharedMesh = null;
            }

            if (ShowWallCellOverlay && grid != null && !grid.IsEmpty)
            {
                OverlayRoot.gameObject.SetActive(true);
                AssignMesh(_wallCellFilter, MazeMeshBuilder.BuildCollisionOverlay(grid, wallsOnly: true, y: 0.04f),
                    WallCellOverlayMaterial ?? DefaultMat(new Color(0.05f, 0.05f, 0.05f, 0.45f), transparent: true));
            }
            else if (_wallCellFilter != null)
            {
                _wallCellFilter.sharedMesh = null;
            }
        }

        private void EnsureChildren()
        {
            WallsRoot = Ensure("Walls", WallsRoot, out _wallsFilter);
            GroundRoot = Ensure("Ground", GroundRoot, out _groundFilter);
            OverlayRoot = Ensure("Overlay", OverlayRoot, out _);
            Transform blocked = OverlayRoot.Find("Blocked");
            if (blocked == null)
            {
                var go = new GameObject("Blocked");
                go.transform.SetParent(OverlayRoot, false);
                blocked = go.transform;
            }

            _blockedFilter = blocked.GetComponent<MeshFilter>() ?? blocked.gameObject.AddComponent<MeshFilter>();
            if (blocked.GetComponent<MeshRenderer>() == null) blocked.gameObject.AddComponent<MeshRenderer>();

            Transform wallCells = OverlayRoot.Find("WallCells");
            if (wallCells == null)
            {
                var go = new GameObject("WallCells");
                go.transform.SetParent(OverlayRoot, false);
                wallCells = go.transform;
            }

            _wallCellFilter = wallCells.GetComponent<MeshFilter>() ?? wallCells.gameObject.AddComponent<MeshFilter>();
            if (wallCells.GetComponent<MeshRenderer>() == null) wallCells.gameObject.AddComponent<MeshRenderer>();
        }

        private Transform Ensure(string name, Transform existing, out MeshFilter filter)
        {
            Transform t = existing != null ? existing : transform.Find(name);
            if (t == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(transform, false);
                t = go.transform;
            }

            filter = t.GetComponent<MeshFilter>() ?? t.gameObject.AddComponent<MeshFilter>();
            if (t.GetComponent<MeshRenderer>() == null) t.gameObject.AddComponent<MeshRenderer>();
            return t;
        }

        private static void AssignMesh(MeshFilter filter, Mesh mesh, Material mat)
        {
            filter.sharedMesh = mesh;
            var r = filter.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
        }

        private static Material DefaultMat(Color color, bool transparent = false)
        {
            Shader shader = Shader.Find(transparent ? "Legacy Shaders/Transparent/Diffuse" : "Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            var mat = new Material(shader) { color = color };
            if (transparent && mat.HasProperty("_Mode"))
            {
                // Best-effort; Standard shader transparency setup varies — color alpha still helps Unlit/Sprites.
            }

            if (transparent)
            {
                mat.SetFloat("_Mode", 3f);
                mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
                mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                mat.SetInt("_ZWrite", 0);
                mat.DisableKeyword("_ALPHATEST_ON");
                mat.EnableKeyword("_ALPHABLEND_ON");
                mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
                mat.renderQueue = 3000;
            }

            return mat;
        }
    }
}
