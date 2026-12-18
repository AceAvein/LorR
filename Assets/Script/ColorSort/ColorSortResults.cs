using UnityEngine;
using UnityEngine.SceneManagement;

public struct ColorSortReport
{
    public float accuracy;
    public int completionTime;
    public int correct;
    public int incorrect;
}

public class ColorSortResults : MonoBehaviour
{
    public void Show(ColorSortReport report)
    {
        ProgressionSessionRecorder.Record(
            ProgressionConfig.ObjectPlacement,
            report.accuracy,
            new System.Collections.Generic.Dictionary<string, object>
            {
                { "accuracy", report.accuracy },
                { "completionTime", report.completionTime },
                { "correct", report.correct },
                { "incorrect", report.incorrect },
                { "phase", ObjectPlacementPhaseConfig.ActivePhase },
                { "mode", ObjectPlacementGuidedMode.IsActive
                    ? ProgressionConfig.ModeGuided
                    : ProgressionConfig.ModeUnguided }
            });

        // Legacy Guided-only scenes may skip UI when mode flag is off.
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !ObjectPlacementGuidedMode.IsActive)
            return;

        // Guided: show scene-authored ResultsScreen as-is (Simulation + Exit). Do not rebuild / inject.
        if (ObjectPlacementGuidedMode.IsActive)
        {
            gameObject.SetActive(true);
            Transform guidedPanel = transform.Find("ResultsPanel");
            if (guidedPanel != null)
                guidedPanel.gameObject.SetActive(true);
            return;
        }

        Transform panel = transform.Find("ResultsPanel");
        if (panel == null)
            panel = transform;
        panel.gameObject.SetActive(true);
        ResultsPanelStyle.FitPanel(panel, "ColorSort/ResultsPanel");
        ResultsPanelStyle.ClearValues(panel);

        ResultsPanelStyle.AddValue(panel, "Value_Accuracy", 0).text = report.accuracy.ToString("0") + "%";
        ResultsPanelStyle.AddValue(panel, "Value_CompletionTime", 1).text = report.completionTime + "s";
        ResultsPanelStyle.AddValue(panel, "Value_Correct", 2).text = report.correct.ToString();
        ResultsPanelStyle.AddValue(panel, "Value_Incorrect", 3).text = report.incorrect.ToString();
    }
}
