using UnityEngine;
using DynaK.Game;

namespace DynaK.UI
{
    /// <summary>Top-right level switcher for the sandbox (keeps clear of the node value panel when selected).</summary>
    public sealed class LevelSelectPanel : MonoBehaviour
    {
        public PlanningSandbox Sandbox;
        public float Margin = 12f;
        public float Width = 180f;
        public float RowHeight = 24f;

        private void OnGUI()
        {
            if (Sandbox == null) return;
            LevelData[] levels = Sandbox.Levels;
            if (levels == null || levels.Length == 0) return;

            float height = 28f + levels.Length * (RowHeight + 4f) + 8f;
            // Below propellant + min-speed HUDs (top-left), away from the node value panel (top-right).
            float x = Margin;
            float y = Margin + 148f;
            var box = new Rect(x, y, Width, height);
            GUI.Box(box, "Levels");

            for (int i = 0; i < levels.Length; i++)
            {
                LevelData level = levels[i];
                if (level == null) continue;
                string name = string.IsNullOrEmpty(level.DisplayName) ? level.Id : level.DisplayName;
                bool current = Sandbox.Level == level;
                var row = new Rect(box.x + 8f, box.y + 26f + i * (RowHeight + 4f), box.width - 16f, RowHeight);
                if (current)
                {
                    GUI.Label(row, "▸ " + name);
                }
                else if (GUI.Button(row, name))
                {
                    Sandbox.LoadLevel(level);
                }
            }
        }
    }
}
