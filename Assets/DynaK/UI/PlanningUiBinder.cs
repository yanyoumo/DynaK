using UnityEngine;
using DynaK.Game;

namespace DynaK.UI
{
    /// <summary>
    /// Wires timeline / execute / result / UX chrome to the sandbox/editor objects in the scene.
    /// Put this on the same GameObject as <see cref="PlanningSandbox"/> (or any parent).
    /// </summary>
    [RequireComponent(typeof(TimelineView))]
    public sealed class PlanningUiBinder : MonoBehaviour
    {
        public PlanEditorController Editor;
        public OrbitCameraController CameraController;
        public PlaybackController Playback;
        public GameStateMachine StateMachine;
        public PlanningSandbox Sandbox;

        private void Awake()
        {
            var timeline = GetComponent<TimelineView>();
            if (Editor == null) Editor = GetComponent<PlanEditorController>() ?? FindObjectOfType<PlanEditorController>();
            if (CameraController == null) CameraController = FindObjectOfType<OrbitCameraController>();
            if (Playback == null) Playback = FindObjectOfType<PlaybackController>();
            if (StateMachine == null) StateMachine = GetComponent<GameStateMachine>() ?? FindObjectOfType<GameStateMachine>();
            if (Sandbox == null) Sandbox = GetComponent<PlanningSandbox>() ?? FindObjectOfType<PlanningSandbox>();

            timeline.Editor = Editor;
            timeline.CameraController = CameraController;
            timeline.Playback = Playback;
            timeline.StateMachine = StateMachine;

            var execute = GetComponent<ExecuteButton>();
            if (execute != null) execute.StateMachine = StateMachine;

            var result = GetComponent<ResultPanel>();
            if (result != null) result.StateMachine = StateMachine;

            var prop = GetComponent<PropellantBar>();
            if (prop != null)
            {
                prop.Editor = Editor;
                prop.Playback = Playback;
            }

            var minHud = GetComponent<MinSpeedHud>();
            if (minHud != null) minHud.Editor = Editor;

            var playhead = GetComponent<PlayheadHud>();
            if (playhead != null)
            {
                playhead.Editor = Editor;
                playhead.Playback = Playback;
            }

            var levels = GetComponent<LevelSelectPanel>();
            if (levels != null) levels.Sandbox = Sandbox;
        }
    }
}
