using UnityEngine;
using DynaK.Game;

namespace DynaK.UI
{
    /// <summary>
    /// Wires <see cref="TimelineView"/> to the sandbox/editor objects in the scene.
    /// Put this on the same GameObject as <see cref="PlanningSandbox"/> (or any parent).
    /// </summary>
    [RequireComponent(typeof(TimelineView))]
    public sealed class PlanningUiBinder : MonoBehaviour
    {
        public PlanEditorController Editor;
        public OrbitCameraController CameraController;
        public PlaybackController Playback;

        private void Awake()
        {
            var timeline = GetComponent<TimelineView>();
            if (Editor == null) Editor = GetComponent<PlanEditorController>() ?? FindObjectOfType<PlanEditorController>();
            if (CameraController == null) CameraController = FindObjectOfType<OrbitCameraController>();
            if (Playback == null) Playback = FindObjectOfType<PlaybackController>();
            timeline.Editor = Editor;
            timeline.CameraController = CameraController;
            timeline.Playback = Playback;
        }
    }
}
