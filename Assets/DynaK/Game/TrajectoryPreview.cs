using System.Collections.Generic;
using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// World-space preview polyline from a <see cref="Trajectory"/>. Vertices are thinned in world space
    /// (and optionally against the current camera), coloured by speed / minImpactSpeed, and lifted above
    /// the ground to avoid z-fighting. Does not affect simulation hashes.
    /// </summary>
    [RequireComponent(typeof(LineRenderer))]
    public sealed class TrajectoryPreview : MonoBehaviour
    {
        public Camera ViewCamera;
        public float LiftY = 0.06f;
        public float Width = 0.08f;
        public double WorstCasePxPerMeter = 200;
        public bool ThinAgainstCamera = true;
        public Color SlowColor = new Color(0.9f, 0.25f, 0.2f);
        public Color FastColor = new Color(0.25f, 0.85f, 0.35f);

        private LineRenderer _line;
        private Trajectory _traj;
        private long _minImpact;

        private void Awake()
        {
            EnsureLine();
        }

        private void EnsureLine()
        {
            if (_line != null) return;
            _line = GetComponent<LineRenderer>();
            _line.useWorldSpace = true;
            _line.alignment = LineAlignment.View;
            _line.textureMode = LineTextureMode.Stretch;
            _line.numCapVertices = 2;
            _line.numCornerVertices = 2;
            _line.widthMultiplier = Width;
            _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _line.receiveShadows = false;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Color");
            _line.material = new Material(shader);
            _line.startColor = Color.white;
            _line.endColor = Color.white;
        }

        public void SetTrajectory(Trajectory traj, long minImpactSpeed)
        {
            EnsureLine();
            _traj = traj;
            _minImpact = minImpactSpeed <= 0 ? 1 : minImpactSpeed;
            Rebuild();
        }

        public void Clear()
        {
            EnsureLine();
            _traj = null;
            _line.positionCount = 0;
        }

        public void Rebuild()
        {
            EnsureLine();
            if (_traj == null || _traj.Samples.Count == 0)
            {
                _line.positionCount = 0;
                return;
            }

            long minDist = TrajectoryThinning.MinDistFromPxPerMeter(WorstCasePxPerMeter);
            int[] indices = TrajectoryThinning.Thin(_traj.Samples, minDist);

            if (ThinAgainstCamera && ViewCamera != null && indices.Length > 2)
            {
                indices = ThinByScreen(indices, _traj.Samples, ViewCamera, 1.0f);
            }

            _line.positionCount = indices.Length;
            var colors = new GradientColorKey[Mathf.Min(8, indices.Length)];
            var alphas = new GradientAlphaKey[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f),
            };

            for (int i = 0; i < indices.Length; i++)
            {
                TrajectorySample s = _traj.Samples[indices[i]];
                Vector3 p = SimToWorld.Pos(s.Pos, LiftY);
                _line.SetPosition(i, p);
            }

            // Approximate colour by sampling a few points along the thinned path.
            int colorSamples = Mathf.Clamp(indices.Length, 2, 8);
            colors = new GradientColorKey[colorSamples];
            for (int i = 0; i < colorSamples; i++)
            {
                float t = colorSamples == 1 ? 0f : i / (float)(colorSamples - 1);
                int idx = indices[Mathf.RoundToInt(t * (indices.Length - 1))];
                float ratio = (float)((double)_traj.Samples[idx].Speed / _minImpact);
                colors[i] = new GradientColorKey(Color.Lerp(SlowColor, FastColor, Mathf.Clamp01(ratio)), t);
            }

            var g = new Gradient();
            g.SetKeys(colors, alphas);
            _line.colorGradient = g;
            _line.widthMultiplier = Width;
        }

        private void LateUpdate()
        {
            // Re-thin when the camera moves a lot would be nice; for MVP rebuild is driven by SetTrajectory.
        }

        /// <summary>Drop points whose projected screen distance to the previous kept point is below <paramref name="minPixels"/>.</summary>
        public static int[] ThinByScreen(int[] indices, IReadOnlyList<TrajectorySample> samples, Camera cam, float minPixels)
        {
            if (indices.Length <= 2) return indices;
            var kept = new List<int>(indices.Length) { indices[0] };
            Vector3 last = cam.WorldToScreenPoint(SimToWorld.Pos(samples[indices[0]].Pos));
            float minSq = minPixels * minPixels;
            for (int i = 1; i < indices.Length - 1; i++)
            {
                Vector3 scr = cam.WorldToScreenPoint(SimToWorld.Pos(samples[indices[i]].Pos));
                if (scr.z <= 0f) continue;
                float dx = scr.x - last.x, dy = scr.y - last.y;
                if (dx * dx + dy * dy >= minSq)
                {
                    kept.Add(indices[i]);
                    last = scr;
                }
            }

            int lastIdx = indices[indices.Length - 1];
            if (kept[kept.Count - 1] != lastIdx) kept.Add(lastIdx);
            return kept.ToArray();
        }
    }
}
