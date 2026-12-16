using System;
using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Planning → Executing → Result → (Retry / Adjust) Planning.
    /// Execute reuses the planning preview trajectory after an optional hash self-check against a fresh
    /// <see cref="Simulator.Run"/> (plan §4.6).
    /// </summary>
    public sealed class GameStateMachine : MonoBehaviour
    {
        public PlanEditorController Editor;
        public PlaybackController Playback;
        public OrbitCameraController CameraController;
        public MissileView FollowMissile;

        /// <summary>When true (default), re-run the simulator on Execute and assert hash == preview.</summary>
        public bool VerifyConsistency = true;

        /// <summary>Enable soft camera follow of the missile while Executing (player can still orbit).</summary>
        public bool FollowOnExecute;

        public event Action PhaseChanged;
        public event Action Executed;
        public event Action ReturnedToPlanning;

        private GamePhase _phase = GamePhase.Planning;
        private ExecutionOutcome _lastOutcome;
        private bool _hasOutcome;

        public GamePhase Phase
        {
            get { return _phase; }
        }

        public bool HasOutcome
        {
            get { return _hasOutcome; }
        }

        public ExecutionOutcome LastOutcome
        {
            get { return _lastOutcome; }
        }

        public bool CanExecute
        {
            get { return _phase == GamePhase.Planning && Editor != null && Editor.Built != null; }
        }

        public bool CanReturnToPlanning
        {
            get { return _phase == GamePhase.Result || _phase == GamePhase.Executing; }
        }

        private void OnEnable()
        {
            if (Playback != null) Playback.Finished += OnPlaybackFinished;
        }

        private void OnDisable()
        {
            if (Playback != null) Playback.Finished -= OnPlaybackFinished;
        }

        private void Start()
        {
            // Late subscribe in case Playback was assigned after OnEnable.
            if (Playback != null)
            {
                Playback.Finished -= OnPlaybackFinished;
                Playback.Finished += OnPlaybackFinished;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Space))
            {
                if (_phase == GamePhase.Planning) Execute();
                else if (_phase == GamePhase.Executing && Playback != null)
                {
                    if (Playback.IsPlaying) Playback.Pause();
                    else Playback.Play();
                }
            }

            if (Input.GetKeyDown(KeyCode.R) && _phase == GamePhase.Result)
            {
                ReturnToPlanning();
            }
        }

        /// <summary>Lock the plan, verify preview hash, and start playback.</summary>
        public void Execute()
        {
            if (!CanExecute) return;

            BuiltLevel built = Editor.Built;
            ExecutionOutcome outcome = ExecutionGate.Prepare(
                Editor.Trajectory,
                built.Initial,
                Editor.Plan,
                built.Level,
                VerifyConsistency);

            _lastOutcome = outcome;
            _hasOutcome = true;

            if (!outcome.ConsistencyOk)
            {
                Debug.LogError(
                    "DynaK: preview/execution trajectory hash mismatch — preview="
                    + outcome.PreviewHash.ToString("x16")
                    + " execution=" + outcome.ExecutionHash.ToString("x16")
                    + ". Playing the fresh execution run.");
            }

            Editor.Locked = true;
            if (Playback != null)
            {
                Playback.Finished -= OnPlaybackFinished;
                Playback.Finished += OnPlaybackFinished;
                Playback.SetTrajectory(outcome.Trajectory);
                Playback.Play();
            }

            if (CameraController != null && FollowOnExecute)
            {
                Transform follow = FollowMissile != null ? FollowMissile.transform
                    : (Editor.Missile != null ? Editor.Missile.transform : null);
                if (follow != null) CameraController.SetFollow(follow, enabled: true);
            }

            SetPhase(GamePhase.Executing);
            if (Executed != null) Executed.Invoke();
        }

        /// <summary>Stop playback and show the Result panel (win / fail reason).</summary>
        public void EnterResult()
        {
            if (_phase != GamePhase.Executing) return;
            if (Playback != null && Playback.IsPlaying) Playback.Pause();
            SetPhase(GamePhase.Result);
        }

        /// <summary>Unlock the plan and return to Planning, keeping the current Plan (Retry / Adjust).</summary>
        public void ReturnToPlanning()
        {
            if (!CanReturnToPlanning) return;

            if (Playback != null) Playback.Stop();
            if (Editor != null)
            {
                Editor.Locked = false;
                Editor.Recompute(resetPlayhead: true);
            }

            if (CameraController != null) CameraController.FollowEnabled = false;

            SetPhase(GamePhase.Planning);
            if (ReturnedToPlanning != null) ReturnedToPlanning.Invoke();
        }

        /// <summary>Alias for <see cref="ReturnToPlanning"/> (Result panel button).</summary>
        public void Retry()
        {
            ReturnToPlanning();
        }

        /// <summary>Alias for <see cref="ReturnToPlanning"/> (Result panel "Adjust plan").</summary>
        public void AdjustPlan()
        {
            ReturnToPlanning();
        }

        public void SetPlaybackSpeed(float speed)
        {
            if (Playback != null) Playback.PlaybackSpeed = Mathf.Max(0.1f, speed);
        }

        private void OnPlaybackFinished()
        {
            if (_phase == GamePhase.Executing) EnterResult();
        }

        private void SetPhase(GamePhase phase)
        {
            if (_phase == phase) return;
            _phase = phase;
            if (PhaseChanged != null) PhaseChanged.Invoke();
        }
    }
}
