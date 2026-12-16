using UnityEngine;
using DynaK.Game;
using DynaK.Sim;

namespace DynaK.UI
{
    /// <summary>
    /// Top-left propellant remaining bar + sparkline from the current preview trajectory.
    /// Marks the exhaustion tick when propellant hits zero mid-run.
    /// </summary>
    public sealed class PropellantBar : MonoBehaviour
    {
        public PlanEditorController Editor;
        public PlaybackController Playback;
        public float Margin = 12f;
        public float Width = 220f;
        public float Height = 64f;

        private void OnGUI()
        {
            if (Editor == null || Editor.Trajectory == null || Editor.Built == null) return;

            Trajectory traj = Editor.Trajectory;
            long minImpact = Editor.Built.Level.Params.MinImpactSpeed;
            TrajectoryInsight insight = TrajectoryInsights.Analyse(traj, minImpact);

            var box = new Rect(Margin, Margin, Width, Height);
            GUI.Box(box, "Propellant");

            float frac = (float)insight.RemainingFraction;
            var bar = new Rect(box.x + 10f, box.y + 26f, box.width - 20f, 14f);
            GUI.Box(bar, GUIContent.none);
            var fill = new Rect(bar.x, bar.y, bar.width * Mathf.Clamp01(frac), bar.height);
            Color prev = GUI.color;
            GUI.color = Color.Lerp(new Color(0.9f, 0.35f, 0.25f), new Color(0.35f, 0.8f, 0.45f), Mathf.Clamp01(frac));
            GUI.DrawTexture(fill, Texture2D.whiteTexture);
            GUI.color = prev;

            string label = (insight.FinalPropellant / 1048576.0).ToString("0.00") + " / "
                + (insight.InitialPropellant / 1048576.0).ToString("0.00") + " kg";
            if (insight.Exhausted)
            {
                label += "  empty @" + insight.ExhaustionTick;
            }

            GUI.Label(new Rect(box.x + 10f, box.y + 42f, box.width - 20f, 18f), label);

            // Tiny sparkline of remaining fraction along the run.
            double[] samples = TrajectoryInsights.PropellantFractions(traj, 32);
            if (samples.Length > 1)
            {
                float sx = box.x + 10f;
                float sy = box.y + 22f;
                float sw = box.width - 20f;
                float sh = 4f;
                for (int i = 1; i < samples.Length; i++)
                {
                    float x0 = sx + (i - 1) / (float)(samples.Length - 1) * sw;
                    float x1 = sx + i / (float)(samples.Length - 1) * sw;
                    float y0 = sy - (float)samples[i - 1] * sh;
                    float y1 = sy - (float)samples[i] * sh;
                    DrawLine(new Vector2(x0, y0), new Vector2(x1, y1), new Color(0.7f, 0.85f, 1f, 0.7f));
                }
            }
        }

        private static Texture2D _pixel;

        private static void DrawLine(Vector2 a, Vector2 b, Color color)
        {
            if (_pixel == null)
            {
                _pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _pixel.SetPixel(0, 0, Color.white);
                _pixel.Apply();
            }

            Vector2 d = b - a;
            float len = d.magnitude;
            if (len < 0.5f) return;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Matrix4x4 backup = GUI.matrix;
            Color old = GUI.color;
            GUI.color = color;
            GUIUtility.RotateAroundPivot(angle, a);
            GUI.DrawTexture(new Rect(a.x, a.y - 0.5f, len, 1.2f), _pixel);
            GUI.matrix = backup;
            GUI.color = old;
        }
    }
}
