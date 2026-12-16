using UnityEngine;
using DynaK.Game;
using DynaK.Sim;

namespace DynaK.UI
{
    /// <summary>Centered Result overlay: win/lose, fail reason, impact speed, Adjust / Retry.</summary>
    public sealed class ResultPanel : MonoBehaviour
    {
        public GameStateMachine StateMachine;
        public float PanelWidth = 360f;
        public float PanelHeight = 180f;

        private void OnGUI()
        {
            if (StateMachine == null || StateMachine.Phase != GamePhase.Result) return;
            if (!StateMachine.HasOutcome) return;

            ExecutionOutcome outcome = StateMachine.LastOutcome;
            float x = (Screen.width - PanelWidth) * 0.5f;
            float y = (Screen.height - PanelHeight) * 0.35f;
            var box = new Rect(x, y, PanelWidth, PanelHeight);
            GUI.Box(box, outcome.IsWin ? "Result — WIN" : "Result — FAIL");

            string body = ExecutionGate.DescribeOutcome(outcome);
            if (outcome.FinalStatus == SimStatus.Hit)
            {
                double v = outcome.ImpactSpeed / 4096.0;
                body += "\nImpact speed: " + v.ToString("0.00") + " m/s";
            }

            body += "\nTicks: " + outcome.TickCount;
            body += "\nHash: " + outcome.ExecutionHash.ToString("x8");
            if (!outcome.ConsistencyOk)
            {
                body += "\n⚠ Preview hash mismatch (see console)";
            }

            GUI.Label(new Rect(box.x + 16f, box.y + 36f, box.width - 32f, 80f), body);

            float btnW = 150f;
            float btnH = 32f;
            float btnY = box.yMax - btnH - 16f;
            if (GUI.Button(new Rect(box.x + 20f, btnY, btnW, btnH), "Adjust plan"))
            {
                StateMachine.AdjustPlan();
            }

            if (GUI.Button(new Rect(box.xMax - 20f - btnW, btnY, btnW, btnH), "Retry  (R)"))
            {
                StateMachine.Retry();
            }
        }
    }
}
