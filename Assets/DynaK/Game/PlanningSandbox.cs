using System;
using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Drop-in local demo for M5–M8: loads levels, maze/missile/camera/preview, plan editor,
    /// Planning/Executing/Result, and UX chrome (propellant, min-speed, impact marker, level select).
    /// Create an empty scene, add this component, assign <see cref="Levels"/> (or a single <see cref="Level"/>), press Play.
    /// </summary>
    public sealed class PlanningSandbox : MonoBehaviour
    {
        [Tooltip("Primary / current level. If Levels is set, this is updated when switching.")]
        public LevelData Level;

        [Tooltip("Optional catalogue for the level select panel (3–5 recommended).")]
        public LevelData[] Levels = Array.Empty<LevelData>();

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
        private ImpactMarker _impact;
        private Transform _targetMarker;
        private bool _built;

        private void Start()
        {
            if (Level == null && (Levels == null || Levels.Length == 0))
            {
                Debug.LogError("PlanningSandbox requires a LevelData asset (Level or Levels[]).");
                enabled = false;
                return;
            }

            if (Level == null)
            {
                for (int i = 0; i < Levels.Length; i++)
                {
                    if (Levels[i] != null)
                    {
                        Level = Levels[i];
                        break;
                    }
                }
            }

            if (Level == null)
            {
                Debug.LogError("PlanningSandbox: no non-null LevelData found.");
                enabled = false;
                return;
            }

            EnsureLight();
            BuildHierarchy();
            LoadLevel(Level, seedDemo: SeedDemoPlan);
        }

        /// <summary>Switch level at runtime (keeps hierarchy). Clears the plan unless seeding the dogleg demo.</summary>
        public void LoadLevel(LevelData level, bool seedDemo = false)
        {
            if (level == null || _editor == null) return;
            Level = level;
            if (_state != null && _state.Phase != GamePhase.Planning)
            {
                _state.ReturnToPlanning();
            }

            _editor.LoadLevel(level);
            if (_orbit != null && _editor.Built != null) _orbit.ApplyLevelFraming(_editor.Built.Spec);
            PlaceTargetMarker(_editor.Built != null ? _editor.Built.Spec : null);
            RefreshImpactMarker();

            if (seedDemo && string.Equals(level.Id, "dogleg", StringComparison.OrdinalIgnoreCase))
            {
                SeedDoglegDemoPlan();
            }
            else if (!seedDemo)
            {
                _editor.SetPlan(Plan.Empty, recordHistory: false);
            }
        }

        private void SeedDoglegDemoPlan()
        {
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

        private void BuildHierarchy()
        {
            if (_built) return;
            _built = true;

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

            var impactGo = new GameObject("ImpactMarker");
            impactGo.transform.SetParent(transform, false);
            _impact = impactGo.AddComponent<ImpactMarker>();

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
            _editor.PlanChanged += RefreshImpactMarker;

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

        private void RefreshImpactMarker()
        {
            if (_impact == null || _editor == null || _editor.Built == null) return;
            _impact.SetFromTrajectory(_editor.Trajectory, _editor.Built.Level.Params.MinImpactSpeed);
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
            System.Type timelineType = System.Type.GetType("DynaK.UI.TimelineView, DynaK.UI");
            System.Type binderType = System.Type.GetType("DynaK.UI.PlanningUiBinder, DynaK.UI");
            System.Type executeType = System.Type.GetType("DynaK.UI.ExecuteButton, DynaK.UI");
            System.Type resultType = System.Type.GetType("DynaK.UI.ResultPanel, DynaK.UI");
            System.Type propType = System.Type.GetType("DynaK.UI.PropellantBar, DynaK.UI");
            System.Type minType = System.Type.GetType("DynaK.UI.MinSpeedHud, DynaK.UI");
            System.Type playheadType = System.Type.GetType("DynaK.UI.PlayheadHud, DynaK.UI");
            System.Type levelType = System.Type.GetType("DynaK.UI.LevelSelectPanel, DynaK.UI");

            if (timelineType == null)
            {
                Debug.LogWarning("DynaK.UI not loaded — add UI components manually.");
                return;
            }

            EnsureUi(timelineType);
            EnsureUi(executeType);
            EnsureUi(resultType);
            EnsureUi(propType);
            EnsureUi(minType);
            EnsureUi(playheadType);
            EnsureUi(levelType);
            EnsureUi(binderType);

            Component timeline = gameObject.GetComponent(timelineType);
            timelineType.GetField("Editor").SetValue(timeline, _editor);
            timelineType.GetField("CameraController").SetValue(timeline, _orbit);
            timelineType.GetField("Playback").SetValue(timeline, _playback);
            var smField = timelineType.GetField("StateMachine");
            if (smField != null) smField.SetValue(timeline, _state);

            SetField(executeType, "StateMachine", _state);
            SetField(resultType, "StateMachine", _state);
            SetField(propType, "Editor", _editor);
            SetField(propType, "Playback", _playback);
            SetField(minType, "Editor", _editor);
            SetField(playheadType, "Editor", _editor);
            SetField(playheadType, "Playback", _playback);
            SetField(levelType, "Sandbox", this);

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

        private void EnsureUi(System.Type type)
        {
            if (type == null) return;
            if (gameObject.GetComponent(type) == null) gameObject.AddComponent(type);
        }

        private void SetField(System.Type type, string field, object value)
        {
            if (type == null) return;
            Component c = gameObject.GetComponent(type);
            if (c == null) return;
            var f = type.GetField(field);
            if (f != null) f.SetValue(c, value);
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
