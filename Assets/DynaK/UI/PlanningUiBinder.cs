using UnityEngine;
using DynaK.Game;

namespace DynaK.UI
{
    /// <summary>
    /// Wires timeline / execute / result UI to the sandbox/editor objects in the scene.
    /// Put this on the same GameObject as <see cref="PlanningSandbox"/> (or any parent).
    /// </summary>
    [RequireComponent(typeof(TimelineView))]
    public sealed class PlanningUiBinder : MonoBehaviour
    {
        public PlanEditorController Editor;
        public OrbitCameraController CameraController;
        public PlaybackController Playback;
        public GameStateMachine StateMachine;

        private void Awake()
        {
            var timeline = GetComponent<TimelineView>();
            if (Editor == null) Editor = GetComponent<PlanEditorController>() ?? FindObjectOfType<PlanEditorController>();
            if (CameraController == null) CameraController = FindObjectOfType<OrbitCameraController>();
            if (Playback == null) Playback = FindObjectOfType<PlaybackController>();
            if (StateMachine == null) StateMachine = GetComponent<GameStateMachine>() ?? FindObjectOfType<GameStateMachine>();

            timeline.Editor = Editor;
            timeline.CameraController = CameraController;
            timeline.Playback = Playback;
            timeline.StateMachine = StateMachine;

            var execute = GetComponent<ExecuteButton>();
            if (execute != null) execute.StateMachine = StateMachine;

            var result = GetComponent<ResultPanel>();
            if (result != null) result.StateMachine = StateMachine;
        }
    }
}
