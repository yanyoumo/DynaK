using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// World-space marker at the trajectory's final / impact position (crash, hit, OOB, timeout).
    /// Purely presentational — never feeds the simulator.
    /// </summary>
    public sealed class ImpactMarker : MonoBehaviour
    {
        public float MarkerY = 0.15f;
        public float Radius = 0.35f;
        public Color WinColor = new Color(0.2f, 0.9f, 0.4f, 0.85f);
        public Color FailColor = new Color(0.95f, 0.3f, 0.25f, 0.85f);
        public Color NeutralColor = new Color(0.9f, 0.85f, 0.3f, 0.85f);

        private GameObject _visual;
        private TrajectoryInsight _insight;
        private bool _hasInsight;

        public void SetFromTrajectory(Trajectory traj, long minImpactSpeed)
        {
            if (traj == null || traj.Samples.Count == 0)
            {
                Clear();
                return;
            }

            _insight = TrajectoryInsights.Analyse(traj, minImpactSpeed);
            _hasInsight = true;
            EnsureVisual();
            Apply();
        }

        public void Clear()
        {
            _hasInsight = false;
            if (_visual != null) _visual.SetActive(false);
        }

        private void EnsureVisual()
        {
            if (_visual != null) return;
            _visual = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            _visual.name = "ImpactMarkerVisual";
            _visual.transform.SetParent(transform, false);
            var col = _visual.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying) Object.Destroy(col);
                else Object.DestroyImmediate(col);
            }
        }

        private void Apply()
        {
            if (!_hasInsight || _visual == null) return;
            _visual.SetActive(true);
            _visual.transform.position = SimToWorld.Pos(_insight.FinalPos, MarkerY);
            _visual.transform.localScale = Vector3.one * (Radius * 2f);

            Color c = NeutralColor;
            if (_insight.IsWin) c = WinColor;
            else if (_insight.FinalStatus == SimStatus.Crashed
                     || _insight.FinalStatus == SimStatus.OutOfBounds
                     || _insight.FailReason == FailReason.HitTooSlow
                     || _insight.FinalStatus == SimStatus.Timeout)
            {
                c = FailColor;
            }

            var r = _visual.GetComponent<Renderer>();
            if (r == null) return;
            Shader shader = Shader.Find("Standard");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            r.sharedMaterial = new Material(shader) { color = c };
        }
    }
}
