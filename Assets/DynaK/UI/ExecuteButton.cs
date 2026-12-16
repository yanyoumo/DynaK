using UnityEngine;
using DynaK.Game;
using DynaK.Sim;

namespace DynaK.UI
{
    /// <summary>
    /// Planning: primary Execute button (bottom-right, above the timeline).
    /// Executing: 1× / 2× speed toggles. Result is owned by <see cref="ResultPanel"/>.
    /// </summary>
    public sealed class ExecuteButton : MonoBehaviour
    {
        public GameStateMachine StateMachine;
        public float TimelineHeight = 160f;
        public float Margin = 12f;
        public float ButtonWidth = 140f;
        public float ButtonHeight = 36f;

        private void OnGUI()
        {
            if (StateMachine == null) return;

            float y = Screen.height - TimelineHeight - Margin - ButtonHeight;
            float x = Screen.width - Margin - ButtonWidth;

            if (StateMachine.Phase == GamePhase.Planning)
            {
                GUI.enabled = StateMachine.CanExecute;
                if (GUI.Button(new Rect(x, y, ButtonWidth, ButtonHeight), "Execute  (Space)"))
                {
                    StateMachine.Execute();
                }

                GUI.enabled = true;
                return;
            }

            if (StateMachine.Phase == GamePhase.Executing)
            {
                float speedW = 64f;
                if (GUI.Button(new Rect(x - speedW - 8f, y, speedW, ButtonHeight), "1×"))
                {
                    StateMachine.SetPlaybackSpeed(1f);
                }

                if (GUI.Button(new Rect(x, y, speedW, ButtonHeight), "2×"))
                {
                    StateMachine.SetPlaybackSpeed(2f);
                }

                if (GUI.Button(new Rect(x - speedW * 2f - 16f, y, ButtonWidth, ButtonHeight), "Abort → Plan"))
                {
                    StateMachine.ReturnToPlanning();
                }
            }
        }
    }
}
