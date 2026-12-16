using UnityEngine;
using DynaK.Game;
using DynaK.Sim;

namespace DynaK.UI
{
    /// <summary>
    /// Compact badge: predicted impact speed vs level minimum. Sits under the propellant bar.
    /// </summary>
    public sealed class MinSpeedHud : MonoBehaviour
    {
        public PlanEditorController Editor;
        public float Margin = 12f;
        public float TopOffset = 84f;
        public float Width = 220f;
        public float Height = 52f;

        private void OnGUI()
        {
            if (Editor == null || Editor.Trajectory == null || Editor.Built == null) return;

            long minImpact = Editor.Built.Level.Params.MinImpactSpeed;
            TrajectoryInsight insight = TrajectoryInsights.Analyse(Editor.Trajectory, minImpact);
            double minV = minImpact / 4096.0;

            var box = new Rect(Margin, TopOffset, Width, Height);
            string title;
            string body;
            if (insight.HasImpact)
            {
                double v = insight.ImpactSpeed / 4096.0;
                title = insight.MeetsMinImpact ? "Impact OK" : "Too slow";
                body = v.ToString("0.00") + " / " + minV.ToString("0.00") + " m/s";
            }
            else
            {
                title = "No impact";
                body = "need ≥ " + minV.ToString("0.00") + " m/s · " + insight.FinalStatus;
            }

            GUI.Box(box, title);
            GUI.Label(new Rect(box.x + 10f, box.y + 24f, box.width - 20f, 22f), body);
        }
    }
}
