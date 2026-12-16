using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Presentational missile: a small body + nose built from primitives. Pose comes from
    /// <see cref="TrajectorySampler"/> / playback — never from Physics.
    /// </summary>
    public sealed class MissileView : MonoBehaviour
    {
        public Transform VisualRoot;
        public float BodyLength = 0.55f;
        public float BodyRadius = 0.08f;
        public float HoverY = 0.12f;
        public float HeadingSmooth = 18f;
        public Color BodyColor = new Color(0.85f, 0.88f, 0.95f);
        public Color NoseColor = new Color(0.95f, 0.45f, 0.25f);
        public bool Ghost;

        private float _yaw;
        private bool _built;

        private void OnEnable()
        {
            EnsureVisual();
        }

        public void EnsureVisual()
        {
            if (_built && VisualRoot != null) return;

            if (VisualRoot == null)
            {
                Transform existing = transform.Find("Visual");
                if (existing != null) VisualRoot = existing;
                else
                {
                    var go = new GameObject("Visual");
                    go.transform.SetParent(transform, false);
                    VisualRoot = go.transform;
                }
            }

            if (VisualRoot.childCount == 0)
            {
                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "Body";
                body.transform.SetParent(VisualRoot, false);
                body.transform.localScale = new Vector3(BodyRadius * 2f, BodyLength * 0.5f, BodyRadius * 2f);
                body.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                body.transform.localPosition = new Vector3(0f, 0f, BodyLength * 0.15f);
                DestroyCollider(body);
                ApplyColor(body, BodyColor);

                GameObject nose = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                nose.name = "Nose";
                nose.transform.SetParent(VisualRoot, false);
                nose.transform.localScale = Vector3.one * (BodyRadius * 2.2f);
                nose.transform.localPosition = new Vector3(0f, 0f, BodyLength * 0.55f);
                DestroyCollider(nose);
                ApplyColor(nose, NoseColor);
            }

            // Mark built before applying appearance so SetGhost → EnsureVisual cannot recurse.
            _built = true;
            ApplyGhostAppearance(Ghost);
        }

        public void ApplyPose(TrajectorySampler.Pose pose, bool immediate = false)
        {
            EnsureVisual();
            Vector3 p = SimToWorld.Pos(pose.Pos, HoverY);
            transform.position = p;
            float targetYaw = SimToWorld.HeadingYawDegrees(pose.Heading);
            if (immediate || HeadingSmooth <= 0f)
            {
                _yaw = targetYaw;
            }
            else
            {
                _yaw = Mathf.LerpAngle(_yaw, targetYaw, 1f - Mathf.Exp(-HeadingSmooth * Time.deltaTime));
            }

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
        }

        public void SetGhost(bool ghost)
        {
            Ghost = ghost;
            EnsureVisual();
            ApplyGhostAppearance(ghost);
        }

        private void ApplyGhostAppearance(bool ghost)
        {
            if (VisualRoot == null) return;
            float alpha = ghost ? 0.35f : 1f;
            foreach (var r in VisualRoot.GetComponentsInChildren<Renderer>())
            {
                Color c = r.sharedMaterial != null ? r.sharedMaterial.color : Color.white;
                c.a = alpha;
                if (r.material != null)
                {
                    // instance material so we don't mutate the shared default forever in play mode
                    r.material.color = c;
                }
            }
        }

        private static void DestroyCollider(GameObject go)
        {
            var col = go.GetComponent<Collider>();
            if (col == null) return;
            if (Application.isPlaying) Object.Destroy(col);
            else Object.DestroyImmediate(col);
        }

        private void ApplyColor(GameObject go, Color color)
        {
            var r = go.GetComponent<Renderer>();
            if (r == null) return;
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            r.sharedMaterial = new Material(shader) { color = color };
        }
    }
}
