using UnityEngine;
using DynaK.Game;
using DynaK.Sim;

namespace DynaK.UI
{
    /// <summary>
    /// Optional standalone sliders for the selected plan node (screen top-right).
    /// The main <see cref="TimelineView"/> already embeds the same controls; keep this for
    /// layouts that want the panel without the timeline.
    /// </summary>
    public sealed class ThrottleLateralPanel : MonoBehaviour
    {
        public PlanEditorController Editor;
        public float PanelWidth = 248f;
        public float PanelHeight = 90f;
        public float Margin = 12f;

        private void OnGUI()
        {
            if (Editor == null || Editor.SelectedTick < 0) return;
            Plan plan = Editor.Plan;
            PlanNode node = default(PlanNode);
            bool found = false;
            for (int i = 0; i < plan.Count; i++)
            {
                if (plan[i].Tick == Editor.SelectedTick)
                {
                    node = plan[i];
                    found = true;
                    break;
                }
            }

            if (!found) return;

            var screenRect = new Rect(Screen.width - PanelWidth - Margin, Margin, PanelWidth, PanelHeight);
            GUI.Box(screenRect, "Node @" + node.Tick);
            float u = node.Throttle / (float)Fx.ControlOne;
            float l = node.Lateral / (float)Fx.ControlOne;
            GUI.Label(new Rect(screenRect.x + 10, screenRect.y + 28, 70, 20), "Throttle");
            float nu = GUI.HorizontalSlider(new Rect(screenRect.x + 80, screenRect.y + 32, PanelWidth - 100f, 20), u, 0f, 1f);
            GUI.Label(new Rect(screenRect.x + 10, screenRect.y + 54, 70, 20), "Lateral");
            float nl = GUI.HorizontalSlider(new Rect(screenRect.x + 80, screenRect.y + 58, PanelWidth - 100f, 20), l, -1f, 1f);
            if (!Mathf.Approximately(nu, u) || !Mathf.Approximately(nl, l))
            {
                Editor.SetSelectedValues(
                    Mathf.RoundToInt(nu * Fx.ControlOne),
                    Mathf.RoundToInt(nl * Fx.ControlOne));
            }
        }
    }
}
