using UnityEngine;
using DynaK.Game;
using DynaK.Sim;

namespace DynaK.UI
{
    /// <summary>
    /// IMGUI timeline at the bottom of the screen: scrubber, node diamonds, throttle/lateral mini-curves.
    /// Selected-node throttle/lateral sliders sit in a separate panel at the screen top-right so they
    /// do not overlap the timeline. Node times snap to ticks. Camera orbit (RMB / Alt+LMB) is ignored
    /// so it does not fight node dragging.
    /// </summary>
    public sealed class TimelineView : MonoBehaviour
    {
        public PlanEditorController Editor;
        public OrbitCameraController CameraController;
        public PlaybackController Playback;
        public GameStateMachine StateMachine;
        public float Height = 160f;
        public float CurveHeight = 48f;
        public float NodePanelWidth = 248f;
        public float NodePanelHeight = 90f;
        public float NodePanelMargin = 12f;

        private bool _draggingNode;
        private bool _draggingPlayhead;
        private bool _draggingThrottle;
        private bool _draggingLateral;
        private int _dragTick;

        private void OnGUI()
        {
            if (Editor == null || Editor.Built == null) return;
            if (CameraController != null && CameraController.IsConsumingPointer && Event.current.type != EventType.Repaint
                && Event.current.type != EventType.Layout)
            {
                // Let the camera finish its drag; do not start UI interactions underneath.
                if (!_draggingNode && !_draggingPlayhead && !_draggingThrottle && !_draggingLateral)
                {
                    DrawChromeOnly();
                    return;
                }
            }

            float w = Screen.width;
            float h = Height;
            var area = new Rect(0, Screen.height - h, w, h);
            GUI.Box(area, GUIContent.none);

            Plan plan = Editor.Plan;
            int maxTick = Editor.MaxTick;
            int tps = Editor.TicksPerSecond;
            float pad = 12f;
            var timeline = new Rect(area.x + pad, area.y + 28f, area.width - pad * 2f, 28f);
            var throttleRect = new Rect(timeline.x, timeline.yMax + 6f, timeline.width, CurveHeight);
            var lateralRect = new Rect(timeline.x, throttleRect.yMax + 4f, timeline.width, CurveHeight);

            GUI.Label(new Rect(area.x + pad, area.y + 4f, 420f, 20f),
                "Plan  nodes=" + plan.Count + "/" + Editor.SuggestedMaxNodes
                + "   " + StatusLine()
                + "   Z/Y undo/redo · Del remove · click empty add · drag node");

            DrawCurves(throttleRect, plan, maxTick, true);
            DrawCurves(lateralRect, plan, maxTick, false);
            DrawTimeline(timeline, plan, maxTick, tps);

            // Hide node value panel while the plan is locked (Executing / Result).
            if (Editor.SelectedTick >= 0 && !Editor.Locked)
            {
                DrawValueSliders(plan);
            }

            HandleShortcuts();
        }

        private void DrawChromeOnly()
        {
            float h = Height;
            GUI.Box(new Rect(0, Screen.height - h, Screen.width, h), "Camera drag…");
        }

        private string StatusLine()
        {
            Trajectory t = Editor.Trajectory;
            if (t == null) return "";
            string outcome = t.FinalStatus.ToString();
            if (t.FinalStatus == SimStatus.Hit)
            {
                outcome += t.IsWin ? " WIN" : " too slow";
                outcome += " v=" + (t.ImpactSpeed / 4096.0).ToString("0.0");
            }

            return outcome + "  hash=" + t.Hash.ToString("x8");
        }

        private void DrawTimeline(Rect rect, Plan plan, int maxTick, int tps)
        {
            GUI.Box(rect, GUIContent.none);
            Event e = Event.current;

            // Playhead
            double playhead = Playback != null ? Playback.Playhead : 0;
            float px = TickToX(rect, playhead, maxTick);
            HandlesLine(new Vector2(px, rect.yMin), new Vector2(px, rect.yMax), Color.white);

            // Propellant exhaustion tick (if any).
            if (Editor.Trajectory != null && Editor.Built != null)
            {
                TrajectoryInsight insight = TrajectoryInsights.Analyse(
                    Editor.Trajectory, Editor.Built.Level.Params.MinImpactSpeed);
                if (insight.Exhausted && insight.ExhaustionTick >= 0)
                {
                    float ex = TickToX(rect, insight.ExhaustionTick, maxTick);
                    HandlesLine(new Vector2(ex, rect.yMin), new Vector2(ex, rect.yMax), new Color(1f, 0.45f, 0.2f));
                }
            }

            for (int i = 0; i < plan.Count; i++)
            {
                PlanNode n = plan[i];
                float x = TickToX(rect, n.Tick, maxTick);
                bool sel = n.Tick == Editor.SelectedTick;
                DrawDiamond(new Vector2(x, rect.center.y), sel ? 9f : 7f, sel ? Color.yellow : Color.cyan);
            }

            if (e.type == EventType.MouseDown && rect.Contains(e.mousePosition) && e.button == 0 && !Alt())
            {
                int tick = XToTick(rect, e.mousePosition.x, maxTick);
                int near = PlanEditing.FindNearestNode(plan, tick, Mathf.Max(2, maxTick / 200));
                if (near >= 0 && Mathf.Abs(TickToX(rect, near, maxTick) - e.mousePosition.x) < 10f)
                {
                    Editor.SelectedTick = near;
                    _draggingNode = true;
                    _dragTick = near;
                }
                else if (Mathf.Abs(px - e.mousePosition.x) < 8f)
                {
                    _draggingPlayhead = true;
                    if (Playback != null) Playback.ScrubToTick(tick);
                }
                else
                {
                    Editor.AddNodeAtTick(tick);
                }

                e.Use();
            }

            if (e.type == EventType.MouseDrag && e.button == 0)
            {
                int tick = XToTick(rect, e.mousePosition.x, maxTick);
                if (_draggingNode)
                {
                    Editor.MoveSelectedToTick(tick);
                    _dragTick = Editor.SelectedTick;
                    e.Use();
                }
                else if (_draggingPlayhead && Playback != null)
                {
                    Playback.ScrubToTick(tick);
                    e.Use();
                }
            }

            if (e.type == EventType.MouseUp && e.button == 0)
            {
                _draggingNode = false;
                _draggingPlayhead = false;
            }

            GUI.Label(new Rect(rect.x, rect.yMax - 2f, 80f, 18f), "0s");
            GUI.Label(new Rect(rect.xMax - 50f, rect.yMax - 2f, 50f, 18f), (maxTick / (float)tps).ToString("0") + "s");
        }

        private void DrawCurves(Rect rect, Plan plan, int maxTick, bool throttle)
        {
            GUI.Box(rect, GUIContent.none);
            GUI.Label(new Rect(rect.x, rect.y - 2f, 80f, 16f), throttle ? "Throttle" : "Lateral");

            if (plan.Count == 0)
            {
                float mid = throttle ? rect.yMax - 2f : rect.center.y;
                HandlesLine(new Vector2(rect.x, mid), new Vector2(rect.xMax, mid), Color.gray);
                return;
            }

            Vector2 prev = default(Vector2);
            bool hasPrev = false;
            int steps = Mathf.Clamp(maxTick, 1, 600);
            for (int i = 0; i <= steps; i++)
            {
                int tick = (int)Mathf.Round(i / (float)steps * maxTick);
                ControlSample c = plan.Sample(tick);
                float v = throttle
                    ? c.Throttle / (float)Fx.ControlOne
                    : (c.Lateral / (float)Fx.ControlOne + 1f) * 0.5f;
                float x = TickToX(rect, tick, maxTick);
                float y = Mathf.Lerp(rect.yMax - 2f, rect.yMin + 2f, Mathf.Clamp01(v));
                var p = new Vector2(x, y);
                if (hasPrev) HandlesLine(prev, p, throttle ? new Color(0.4f, 0.8f, 1f) : new Color(1f, 0.7f, 0.3f));
                prev = p;
                hasPrev = true;
            }
        }

        private void DrawValueSliders(Plan plan)
        {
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

            float w = NodePanelWidth;
            float h = NodePanelHeight;
            float m = NodePanelMargin;
            var box = new Rect(Screen.width - w - m, m, w, h);
            GUI.Box(box, "Node t=" + node.Tick);
            float u = node.Throttle / (float)Fx.ControlOne;
            float l = node.Lateral / (float)Fx.ControlOne;
            GUI.Label(new Rect(box.x + 8f, box.y + 26f, 70f, 18f), "Throttle");
            float nu = GUI.HorizontalSlider(new Rect(box.x + 80f, box.y + 30f, w - 100f, 18f), u, 0f, 1f);
            GUI.Label(new Rect(box.x + 8f, box.y + 54f, 70f, 18f), "Lateral");
            float nl = GUI.HorizontalSlider(new Rect(box.x + 80f, box.y + 58f, w - 100f, 18f), l, -1f, 1f);
            if (!Mathf.Approximately(nu, u) || !Mathf.Approximately(nl, l))
            {
                int throttle = Mathf.RoundToInt(nu * Fx.ControlOne);
                int lateral = Mathf.RoundToInt(nl * Fx.ControlOne);
                Editor.SetSelectedValues(throttle, lateral);
            }
        }

        private void HandleShortcuts()
        {
            // Space in Planning/Result belongs to GameStateMachine (Execute / ignored).
            // Only toggle play/pause from the timeline while Executing, or when no state machine is wired.
            Event e = Event.current;
            if (e.type != EventType.KeyDown || e.keyCode != KeyCode.Space || Playback == null) return;
            if (StateMachine != null && StateMachine.Phase != GamePhase.Executing) return;

            if (Playback.IsPlaying) Playback.Pause();
            else Playback.Play();
            e.Use();
        }

        private static bool Alt()
        {
            return Event.current.alt;
        }

        private static float TickToX(Rect rect, double tick, int maxTick)
        {
            float t = maxTick <= 0 ? 0f : (float)(tick / maxTick);
            return Mathf.Lerp(rect.xMin, rect.xMax, Mathf.Clamp01(t));
        }

        private static int XToTick(Rect rect, float x, int maxTick)
        {
            float t = rect.width <= 0 ? 0f : (x - rect.xMin) / rect.width;
            return PlanEditing.SnapTick(Mathf.RoundToInt(Mathf.Clamp01(t) * maxTick), maxTick);
        }

        private static void DrawDiamond(Vector2 c, float r, Color color)
        {
            Vector2 a = new Vector2(c.x, c.y - r);
            Vector2 b = new Vector2(c.x + r, c.y);
            Vector2 d = new Vector2(c.x, c.y + r);
            Vector2 e = new Vector2(c.x - r, c.y);
            HandlesLine(a, b, color);
            HandlesLine(b, d, color);
            HandlesLine(d, e, color);
            HandlesLine(e, a, color);
        }

        private static void HandlesLine(Vector2 a, Vector2 b, Color color)
        {
            // Use GL-less IMGUI: approximate with GUI.DrawTexture stretched — simpler: Handles in OnGUI needs Handles.beginGUI
            Color prev = UnityEngine.GUI.color;
            // Draw a 1px line via a tiny texture stretch
            DrawGuiLine(a, b, color);
            UnityEngine.GUI.color = prev;
        }

        private static Texture2D _pixel;

        private static void DrawGuiLine(Vector2 p1, Vector2 p2, Color color)
        {
            if (_pixel == null)
            {
                _pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false);
                _pixel.SetPixel(0, 0, Color.white);
                _pixel.Apply();
            }

            Vector2 d = p2 - p1;
            float len = d.magnitude;
            if (len < 0.5f) return;
            float angle = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            Matrix4x4 matrixBackup = GUI.matrix;
            Color old = GUI.color;
            GUI.color = color;
            GUIUtility.RotateAroundPivot(angle, p1);
            GUI.DrawTexture(new Rect(p1.x, p1.y - 0.5f, len, 1.5f), _pixel);
            GUI.matrix = matrixBackup;
            GUI.color = old;
        }
    }
}
