using UnityEngine;
using DynaK.Game;
using DynaK.Sim;

namespace DynaK.UI
{
    /// <summary>
    /// Shows ghost/playhead state (tick, speed, propellant, throttle, lateral) while scrubbing in Planning.
    /// </summary>
    public sealed class PlayheadHud : MonoBehaviour
    {
        public PlanEditorController Editor;
        public PlaybackController Playback;
        public float TimelineHeight = 160f;
        public float Margin = 12f;

        private void OnGUI()
        {
            if (Editor == null || Playback == null || Editor.Trajectory == null) return;
            if (Playback.IsPlaying) return;

            TrajectorySampler.Pose pose = TrajectorySampler.At(Editor.Trajectory, Playback.Playhead);
            float y = Screen.height - TimelineHeight - Margin - 48f;
            var box = new Rect(Margin, y, 420f, 40f);
            GUI.Box(box, GUIContent.none);
            string line = "Ghost t=" + pose.TickLo
                + "  v=" + (pose.Speed / 4096.0).ToString("0.00") + " m/s"
                + "  fuel=" + (pose.Propellant / 1048576.0).ToString("0.00") + " kg"
                + "  u=" + (pose.Throttle / (float)Fx.ControlOne).ToString("0.00")
                + "  ℓ=" + (pose.Lateral / (float)Fx.ControlOne).ToString("0.00");
            GUI.Label(new Rect(box.x + 8f, box.y + 10f, box.width - 16f, 24f), line);
        }
    }
}