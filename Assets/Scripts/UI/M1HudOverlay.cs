using MilitarySandbox.Command;
using MilitarySandbox.Core;
using UnityEngine;

namespace MilitarySandbox.UI
{
    /// <summary>
    /// Minimal prototype HUD overlay showing RTwP time state, selection, and controls.
    /// </summary>
    public class M1HudOverlay : MonoBehaviour
    {
        private GUIStyle _boxStyle;
        private GUIStyle _labelStyle;

        private void OnGUI()
        {
            EnsureStyles();

            var timeCtrl = TimeController.Instance;
            string timeText = timeCtrl == null
                ? "TIME: N/A"
                : timeCtrl.IsPaused
                    ? "PAUSED (Space)"
                    : $"RUNNING {timeCtrl.CurrentSpeed:0.#}x (Space = Pause, 1/2/3 = Speed)";

            var selCtrl = SelectionAndOrderController.Instance;
            string selText = "Selection: None";
            string intelText = "";
            if (selCtrl != null)
            {
                if (selCtrl.SelectedDivision != null)
                {
                    selText = $"Selection: {selCtrl.SelectedDivision.DivisionName} ({selCtrl.SelectedUnits.Count} units)";
                }
                else if (selCtrl.SelectedUnits.Count == 1)
                {
                    var u = selCtrl.SelectedUnits[0];
                    selText = $"Selection: {u.UnitName} (Single)";
                    var det = u.GetComponent<MilitarySandbox.Detection.UnitDetection>();
                    var radio = u.GetComponent<MilitarySandbox.Detection.RadioComms>();
                    if (det != null && radio != null)
                    {
                        intelText = $"Sight Mult: {det.CurrentObserverMultiplier:0.##}x | Direct Spotted: {det.DirectSpottedEnemies.Count} | Known (Radio+LoS): {radio.KnownEnemies.Count}";
                    }
                }
            }

            GUILayout.BeginArea(new Rect(16, 16, 560, string.IsNullOrEmpty(intelText) ? 120 : 145), _boxStyle);
            GUILayout.Label($"M1 Prototype | {timeText}", _labelStyle);
            GUILayout.Label(selText, _labelStyle);
            if (!string.IsNullOrEmpty(intelText))
            {
                GUILayout.Label(intelText, _labelStyle);
            }
            GUILayout.Label("Select: LMB = Division | Double-Click / Ctrl+LMB = Single | RMB = Move", _labelStyle);
            GUILayout.Label("Camera: WASD / Arrows = Pan | Scroll = Zoom | Q/E or RMB-Drag = Rotate", _labelStyle);
            GUILayout.EndArea();
        }

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;

            _boxStyle = new GUIStyle(GUI.skin.box)
            {
                padding = new RectOffset(10, 10, 8, 8)
            };
            _labelStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 13,
                wordWrap = true
            };
        }
    }
}
