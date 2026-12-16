using System;
using UnityEngine;
using DynaK.Sim;

namespace DynaK.Game
{
    /// <summary>
    /// Drives a <see cref="MissileView"/> along a trajectory with a continuous playhead (tick units).
    /// Raises <see cref="Finished"/> when autoplay reaches the last sample (GameStateMachine → Result).
    /// </summary>
    public sealed class PlaybackController : MonoBehaviour
    {
        public MissileView Missile;
        public MissileView GhostMissile;
        public float PlaybackSpeed = 1f;

        /// <summary>Fired once when playhead reaches the final tick while playing (not on Pause/Stop).</summary>
        public event Action Finished;

        private Trajectory _traj;
        private double _playhead;
        private bool _playing;
        private int _tps = 120;

        public double Playhead
        {
            get { return _playhead; }
        }

        public bool IsPlaying
        {
            get { return _playing; }
        }

        public bool IsAtEnd
        {
            get
            {
                if (_traj == null || _traj.Samples.Count == 0) return true;
                return _playhead >= _traj.Samples[_traj.Samples.Count - 1].Tick;
            }
        }

        public Trajectory Trajectory
        {
            get { return _traj; }
        }

        public void SetTicksPerSecond(int tps)
        {
            _tps = tps > 0 ? tps : 120;
        }

        public void SetTrajectory(Trajectory traj)
        {
            _traj = traj;
            _playhead = 0;
            _playing = false;
            Apply(showGhost: true);
        }

        public void Play()
        {
            if (_traj == null || _traj.Samples.Count == 0) return;
            if (_playhead >= _traj.Samples[_traj.Samples.Count - 1].Tick)
            {
                _playhead = 0;
            }

            _playing = true;
            if (GhostMissile != null) GhostMissile.gameObject.SetActive(false);
        }

        public void Pause()
        {
            _playing = false;
            Apply(showGhost: true);
        }

        public void Stop()
        {
            _playing = false;
            _playhead = 0;
            Apply(showGhost: true);
        }

        public void ScrubToTick(double tick)
        {
            _playing = false;
            _playhead = tick;
            Apply(showGhost: true);
        }

        private void LateUpdate()
        {
            if (!_playing || _traj == null || _traj.Samples.Count == 0) return;

            double last = _traj.Samples[_traj.Samples.Count - 1].Tick;
            _playhead += Time.deltaTime * PlaybackSpeed * _tps;
            if (_playhead >= last)
            {
                _playhead = last;
                _playing = false;
                Apply(showGhost: false);
                if (Finished != null) Finished.Invoke();
                return;
            }

            Apply(showGhost: false);
        }

        private void Apply(bool showGhost)
        {
            if (_traj == null || _traj.Samples.Count == 0) return;
            TrajectorySampler.Pose pose = TrajectorySampler.At(_traj, _playhead);
            if (Missile != null) Missile.ApplyPose(pose, immediate: !_playing);

            if (GhostMissile != null)
            {
                GhostMissile.gameObject.SetActive(showGhost);
                if (showGhost) GhostMissile.ApplyPose(pose, immediate: true);
            }
        }
    }
}
