using System;
using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Owns the editable <see cref="Plan"/>, undo/redo, and live preview recompute.
    /// Camera input never touches this stack. Rebuilds are synchronous (fast enough per M3 benchmarks).
    /// </summary>
    public sealed class PlanEditorController : MonoBehaviour
    {
        public LevelData Level;
        public TrajectoryPreview Preview;
        public PlaybackController Playback;
        public MazeView Maze;
        public MissileView Missile;
        public int SuggestedMaxNodes = 32;

        public event Action PlanChanged;

        private BuiltLevel _built;
        private PlanHistory _history;
        private Trajectory _traj;
        private int _selectedTick = -1;
        private bool _locked;

        public BuiltLevel Built
        {
            get { return _built; }
        }

        public Plan Plan
        {
            get { return _history != null ? _history.Current : Plan.Empty; }
        }

        public Trajectory Trajectory
        {
            get { return _traj; }
        }

        public int SelectedTick
        {
            get { return _selectedTick; }
            set { _selectedTick = value; }
        }

        public bool CanUndo
        {
            get { return _history != null && _history.CanUndo; }
        }

        public bool CanRedo
        {
            get { return _history != null && _history.CanRedo; }
        }

        public bool Locked
        {
            get { return _locked; }
            set { _locked = value; }
        }

        public int MaxTick
        {
            get { return _built != null ? _built.Level.Params.MaxTicks : 7200; }
        }

        public int TicksPerSecond
        {
            get { return _built != null ? _built.Level.Params.TicksPerSecond : 120; }
        }

        public void LoadLevel(LevelData level)
        {
            Level = level;
            if (level == null) return;
            SuggestedMaxNodes = level.SuggestedMaxNodes > 0 ? level.SuggestedMaxNodes : SuggestedMaxNodes;
            _built = level.Build();
            _history = new PlanHistory(Plan.Empty);
            _selectedTick = -1;
            if (Maze != null) Maze.Build(_built.Spec, _built.Level.Grid);
            if (Playback != null) Playback.SetTicksPerSecond(_built.Level.Params.TicksPerSecond);
            if (Missile != null)
            {
                var pose = new TrajectorySampler.Pose(
                    _built.Initial.Pos, _built.Initial.Heading, _built.Initial.Speed,
                    _built.Initial.Propellant, 0, 0, 0, 0, 0);
                Missile.ApplyPose(pose, immediate: true);
            }

            Recompute(resetPlayhead: true);
        }

        public void SetPlan(Plan plan, bool recordHistory)
        {
            if (_locked || _history == null) return;
            Plan next = plan ?? Plan.Empty;
            if (recordHistory) _history.Commit(next);
            else _history.Reset(next);
            Recompute(resetPlayhead: false);
        }

        public void AddNodeAtTick(int tick)
        {
            if (_locked) return;
            tick = PlanEditing.SnapTick(tick, MaxTick);
            ControlSample sample = Plan.Sample(tick);
            // Soft cap: still allow replace of an existing tick.
            bool exists = false;
            for (int i = 0; i < Plan.Count; i++)
            {
                if (Plan[i].Tick == tick) { exists = true; break; }
            }

            if (!exists && Plan.Count >= SuggestedMaxNodes)
            {
                Debug.LogWarning("Plan node soft limit reached (" + SuggestedMaxNodes + ")");
                return;
            }

            Commit(PlanEditing.AddOrReplace(Plan, tick, sample.Throttle, sample.Lateral, MaxTick));
            _selectedTick = tick;
        }

        public void RemoveSelected()
        {
            if (_locked || _selectedTick < 0) return;
            Commit(PlanEditing.RemoveAtTick(Plan, _selectedTick, MaxTick));
            _selectedTick = -1;
        }

        public void MoveSelectedToTick(int toTick)
        {
            if (_locked || _selectedTick < 0) return;
            toTick = PlanEditing.SnapTick(toTick, MaxTick);
            int from = _selectedTick;
            Commit(PlanEditing.MoveTick(Plan, from, toTick, MaxTick));
            _selectedTick = toTick;
        }

        public void SetSelectedValues(int throttle, int lateral)
        {
            if (_locked || _selectedTick < 0) return;
            Commit(PlanEditing.SetValues(Plan, _selectedTick, throttle, lateral, MaxTick));
        }

        public void Undo()
        {
            if (_locked || _history == null || !_history.CanUndo) return;
            _history.Undo();
            Recompute(resetPlayhead: false);
        }

        public void Redo()
        {
            if (_locked || _history == null || !_history.CanRedo) return;
            _history.Redo();
            Recompute(resetPlayhead: false);
        }

        private void Commit(Plan next)
        {
            _history.Commit(next);
            Recompute(resetPlayhead: false);
        }

        public void Recompute(bool resetPlayhead)
        {
            if (_built == null) return;
            _traj = Simulator.Run(_built.Initial, Plan, _built.Level);
            if (Preview != null) Preview.SetTrajectory(_traj, _built.Level.Params.MinImpactSpeed);
            if (Playback != null)
            {
                if (resetPlayhead) Playback.SetTrajectory(_traj);
                else
                {
                    double keep = Playback.Playhead;
                    Playback.SetTrajectory(_traj);
                    Playback.ScrubToTick(keep);
                }
            }

            if (PlanChanged != null) PlanChanged.Invoke();
        }

        private void Update()
        {
            if (_locked) return;
            bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl)
                || Input.GetKey(KeyCode.LeftCommand) || Input.GetKey(KeyCode.RightCommand);
            if (ctrl && Input.GetKeyDown(KeyCode.Z))
            {
                if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift)) Redo();
                else Undo();
            }

            if (ctrl && Input.GetKeyDown(KeyCode.Y)) Redo();
            if (Input.GetKeyDown(KeyCode.Delete) || Input.GetKeyDown(KeyCode.Backspace)) RemoveSelected();
        }
    }
}
