using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Drop-in local demo for M5–M7: loads a <see cref="LevelData"/>, builds maze/missile/camera/preview,
    /// plan editor, and Planning/Executing/Result state machine.
    /// Create an empty scene, add this component, assign Level, press Play.
    /// </summary>
    public sealed class PlanningSandbox : MonoBehaviour
    {
        public LevelData Level;
        public bool ShowCollisionOverlay = true;
        public bool SeedDemoPlan = true;
        public bool VerifyConsistency = true;
        public bool FollowOnExecute;

        private PlanEditorController _editor;
        private GameStateMachine _state;
        private OrbitCameraController _orbit;
        private TrajectoryPreview _preview;
        private PlaybackController _playback;
        private MissileView _missile;
        private MissileView _ghost;
        private MazeView _maze;
        private Transform _targetMarker;

        private void Start()
        {
            if (Level == null)
            {
                Debug.LogError("PlanningSandbox requires a LevelData asset.");
                enabled = false;
                return;
            }

            EnsureLight();
            BuildHierarchy();
            _editor.LoadLevel(Level);
            _orbit.ApplyLevelFraming(_editor.Built.Spec);
            PlaceTargetMarker(_editor.Built.Spec);

            if (SeedDemoPlan)
            {
                // Same node set as TestLevels.DoglegWinPlan (M3 golden).
                const int one = Fx.ControlOne;
                var demo = new Plan(new[]
                {
                    new PlanNode(0, one, 30000),
                    new PlanNode(20, one, 0),
                    new PlanNode(90, one, -30000),
                    new PlanNode(110, one, 0),
                    new PlanNode(80, 0, 0),
                }, _editor.MaxTick);
                _editor.SetPlan(demo, recordHistory: false);
            }
        }

        private void BuildHierarchy()
        {
            Camera cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                cam = camGo.AddComponent<Camera>();
                cam.tag = "MainCamera";
                camGo.AddComponent<AudioListener>();
            }

            _orbit = cam.GetComponent<OrbitCameraController>() ?? cam.gameObject.AddComponent<OrbitCameraController>();

            var mazeGo = new GameObject("Maze");
            mazeGo.transform.SetParent(transform, false);
            _maze = mazeGo.AddComponent<MazeView>();
            _maze.ShowBlockedOverlay = ShowCollisionOverlay;

            var missileGo = new GameObject("Missile");
            missileGo.transform.SetParent(transform, false);
            _missile = missileGo.AddComponent<MissileView>();

            var ghostGo = new GameObject("GhostMissile");
            ghostGo.transform.SetParent(transform, false);
            _ghost = ghostGo.AddComponent<MissileView>();
            _ghost.Ghost = true;
            _ghost.EnsureVisual();
            _ghost.SetGhost(true);

            var previewGo = new GameObject("TrajectoryPreview");
            previewGo.transform.SetParent(transform, false);
            _preview = previewGo.AddComponent<TrajectoryPreview>();
            _preview.ViewCamera = cam;

            var playbackGo = new GameObject("Playback");
            playbackGo.transform.SetParent(transform, false);
            _playback = playbackGo.AddComponent<PlaybackController>();
            _playback.Missile = _missile;
            _playback.GhostMissile = _ghost;

            _editor = gameObject.GetComponent<PlanEditorController>() ?? gameObject.AddComponent<PlanEditorController>();
            _editor.Level = Level;
            _editor.Preview = _preview;
            _editor.Playback = _playback;
            _editor.Maze = _maze;
            _editor.Missile = _missile;

            _state = gameObject.GetComponent<GameStateMachine>() ?? gameObject.AddComponent<GameStateMachine>();
            _state.Editor = _editor;
            _state.Playback = _playback;
            _state.CameraController = _orbit;
            _state.FollowMissile = _missile;
            _state.VerifyConsistency = VerifyConsistency;
            _state.FollowOnExecute = FollowOnExecute;

            _orbit.SetFollow(_missile.transform, enabled: false);
            TryAddUi();

            var targetGo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            targetGo.name = "Target";
            Object.Destroy(targetGo.GetComponent<Collider>());
            targetGo.transform.SetParent(transform, false);
            _targetMarker = targetGo.transform;
            var r = targetGo.GetComponent<Renderer>();
            if (r != null)
            {
                Shader shader = Shader.Find("Standard");
                r.sharedMaterial = new Material(shader != null ? shader : Shader.Find("Sprites/Default"))
                {
                    color = new Color(0.25f, 0.9f, 0.4f, 0.7f)
                };
            }
        }

        private void PlaceTargetMarker(LevelSpec spec)
        {
            if (_targetMarker == null || spec == null) return;
            _targetMarker.position = SimToWorld.Pos(spec.TargetX, spec.TargetY, 0.05f);
            float d = (float)spec.TargetRadius * 2f;
            _targetMarker.localScale = new Vector3(d, 0.05f, d);
        }

        private void TryAddUi()
        {
            // DynaK.Game must not reference DynaK.UI at compile time (UI already references Game).
            System.Type timelineType = System.Type.GetType("DynaK.UI.TimelineView, DynaK.UI");
            System.Type binderType = System.Type.GetType("DynaK.UI.PlanningUiBinder, DynaK.UI");
            System.Type executeType = System.Type.GetType("DynaK.UI.ExecuteButton, DynaK.UI");
            System.Type resultType = System.Type.GetType("DynaK.UI.ResultPanel, DynaK.UI");
            if (timelineType == null)
            {
                Debug.LogWarning("DynaK.UI not loaded — add TimelineView / ExecuteButton / ResultPanel manually.");
                return;
            }

            Component timeline = gameObject.GetComponent(timelineType) ?? gameObject.AddComponent(timelineType);
            if (executeType != null && gameObject.GetComponent(executeType) == null)
            {
                gameObject.AddComponent(executeType);
            }

            if (resultType != null && gameObject.GetComponent(resultType) == null)
            {
                gameObject.AddComponent(resultType);
            }

            if (binderType != null && gameObject.GetComponent(binderType) == null)
            {
                gameObject.AddComponent(binderType);
            }

            timelineType.GetField("Editor").SetValue(timeline, _editor);
            timelineType.GetField("CameraController").SetValue(timeline, _orbit);
            timelineType.GetField("Playback").SetValue(timeline, _playback);
            var smField = timelineType.GetField("StateMachine");
            if (smField != null) smField.SetValue(timeline, _state);

            if (executeType != null)
            {
                Component execute = gameObject.GetComponent(executeType);
                if (execute != null)
                {
                    executeType.GetField("StateMachine").SetValue(execute, _state);
                }
            }

            if (resultType != null)
            {
                Component result = gameObject.GetComponent(resultType);
                if (result != null)
                {
                    resultType.GetField("StateMachine").SetValue(result, _state);
                }
            }

            if (binderType != null)
            {
                Component binder = gameObject.GetComponent(binderType);
                if (binder != null)
                {
                    binderType.GetField("Editor").SetValue(binder, _editor);
                    binderType.GetField("CameraController").SetValue(binder, _orbit);
                    binderType.GetField("Playback").SetValue(binder, _playback);
                    var bSm = binderType.GetField("StateMachine");
                    if (bSm != null) bSm.SetValue(binder, _state);
                }
            }
        }

        private static void EnsureLight()
        {
            if (Object.FindObjectOfType<Light>() != null) return;
            var go = new GameObject("Directional Light");
            var light = go.AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            light.intensity = 1.1f;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.35f, 0.38f, 0.42f);
        }
    }
}
