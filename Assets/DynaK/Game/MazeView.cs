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

        private Transform _blockedRoot;
        private Transform _wallCellRoot;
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
            AssignMesh(WallsRoot, walls, WallMaterial ?? DefaultMat(new Color(0.75f, 0.55f, 0.3f)));

            Mesh ground = MazeMeshBuilder.BuildGround(spec.BoundsMinX, spec.BoundsMinY, spec.BoundsMaxX, spec.BoundsMaxY, 0f);
            AssignMesh(GroundRoot, ground, GroundMaterial ?? DefaultMat(new Color(0.22f, 0.24f, 0.26f)));

            if (ShowBlockedOverlay && grid != null && !grid.IsEmpty)
            {
                OverlayRoot.gameObject.SetActive(true);
                _blockedRoot.gameObject.SetActive(true);
                AssignMesh(_blockedRoot, MazeMeshBuilder.BuildCollisionOverlay(grid, wallsOnly: false),
                    BlockedOverlayMaterial ?? DefaultMat(new Color(1f, 0.25f, 0.2f, 0.35f), transparent: true));
            }
            else if (_blockedRoot != null)
            {
                ClearMesh(_blockedRoot);
                _blockedRoot.gameObject.SetActive(false);
            }

            if (ShowWallCellOverlay && grid != null && !grid.IsEmpty)
            {
                OverlayRoot.gameObject.SetActive(true);
                _wallCellRoot.gameObject.SetActive(true);
                AssignMesh(_wallCellRoot, MazeMeshBuilder.BuildCollisionOverlay(grid, wallsOnly: true, y: 0.04f),
                    WallCellOverlayMaterial ?? DefaultMat(new Color(0.05f, 0.05f, 0.05f, 0.45f), transparent: true));
            }
            else if (_wallCellRoot != null)
            {
                ClearMesh(_wallCellRoot);
                _wallCellRoot.gameObject.SetActive(false);
            }
        }

        private void EnsureChildren()
        {
            WallsRoot = EnsureChild("Walls", WallsRoot);
            GroundRoot = EnsureChild("Ground", GroundRoot);
            OverlayRoot = EnsureChild("Overlay", OverlayRoot, meshComponents: false);
            _blockedRoot = EnsureChild("Blocked", OverlayRoot.Find("Blocked"), OverlayRoot);
            _wallCellRoot = EnsureChild("WallCells", OverlayRoot.Find("WallCells"), OverlayRoot);
        }

        private Transform EnsureChild(string name, Transform existing, Transform parent = null, bool meshComponents = true)
        {
            Transform t = existing;
            // Unity overloaded == — treat destroyed refs as missing.
            if (t == null)
            {
                Transform searchRoot = parent != null ? parent : transform;
                t = searchRoot.Find(name);
            }

            if (t == null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(parent != null ? parent : transform, false);
                t = go.transform;
            }

            if (meshComponents)
            {
                EnsureMeshComponents(t.gameObject);
            }

            return t;
        }

        private static MeshFilter EnsureMeshComponents(GameObject go)
        {
            // Do not use `??` with UnityEngine.Object — destroyed components are not C# null.
            MeshFilter filter = go.GetComponent<MeshFilter>();
            if (filter == null) filter = go.AddComponent<MeshFilter>();

            MeshRenderer renderer = go.GetComponent<MeshRenderer>();
            if (renderer == null) go.AddComponent<MeshRenderer>();

            return filter;
        }

        private static void AssignMesh(Transform root, Mesh mesh, Material mat)
        {
            if (root == null) return;
            MeshFilter filter = EnsureMeshComponents(root.gameObject);
            filter.sharedMesh = mesh;
            MeshRenderer renderer = filter.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = root.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = mat;
        }

        private static void ClearMesh(Transform root)
        {
            if (root == null) return;
            MeshFilter filter = root.GetComponent<MeshFilter>();
            if (filter != null) filter.sharedMesh = null;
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
