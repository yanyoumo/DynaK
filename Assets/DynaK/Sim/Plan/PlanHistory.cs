using System;
using System.Collections.Generic;

namespace DynaK.Sim
{
    /// <summary>
    /// Undo/redo stack of immutable <see cref="Plan"/> snapshots. Camera / UI state never goes here —
    /// only the plan the simulator consumes.
    /// </summary>
    public sealed class PlanHistory
    {
        private readonly List<Plan> _undo = new List<Plan>();
        private readonly List<Plan> _redo = new List<Plan>();
        private Plan _current;
        private readonly int _maxDepth;

        public PlanHistory(Plan initial, int maxDepth = 100)
        {
            _current = initial ?? Plan.Empty;
            _maxDepth = Math.Max(1, maxDepth);
        }

        public Plan Current
        {
            get { return _current; }
        }

        public bool CanUndo
        {
            get { return _undo.Count > 0; }
        }

        public bool CanRedo
        {
            get { return _redo.Count > 0; }
        }

        public int UndoCount
        {
            get { return _undo.Count; }
        }

        public int RedoCount
        {
            get { return _redo.Count; }
        }

        /// <summary>Pushes the current plan onto the undo stack and installs <paramref name="next"/>.</summary>
        public void Commit(Plan next)
        {
            if (next == null) throw new ArgumentNullException("next");
            _undo.Add(_current);
            if (_undo.Count > _maxDepth)
            {
                _undo.RemoveAt(0);
            }

            _current = next;
            _redo.Clear();
        }

        /// <summary>Replaces the current plan without recording history (e.g. initial load).</summary>
        public void Reset(Plan plan)
        {
            _current = plan ?? Plan.Empty;
            _undo.Clear();
            _redo.Clear();
        }

        public Plan Undo()
        {
            if (!CanUndo) return _current;
            _redo.Add(_current);
            _current = _undo[_undo.Count - 1];
            _undo.RemoveAt(_undo.Count - 1);
            return _current;
        }

        public Plan Redo()
        {
            if (!CanRedo) return _current;
            _undo.Add(_current);
            _current = _redo[_redo.Count - 1];
            _redo.RemoveAt(_redo.Count - 1);
            return _current;
        }
    }
}
