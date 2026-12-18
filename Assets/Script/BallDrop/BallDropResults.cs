using UnityEngine;
using UnityEngine.SceneManagement;

public class BallDropResults : MonoBehaviour
{
    public void Show(BallDropReport report)
    {
        ProgressionSessionRecorder.Record(
            ProgressionConfig.BallDrop,
            report.interceptionRate,
            new System.Collections.Generic.Dictionary<string, object>
            {
                { "interceptionRate", report.interceptionRate },
                { "success", report.success },
                { "fail", report.fail },
                { "averageReaction", report.averageReaction },
                { "phase", BallDropRound.Instance != null ? BallDropRound.Instance.ActivePhase : BallDropPhaseConfig.ActivePhase },
                { "mode", BallDropGuidedMode.IsActive
                    ? ProgressionConfig.ModeGuided
                    : ProgressionConfig.ModeUnguided }
            });

        // Legacy Guided-only scenes may skip UI when mode flag is off.
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !BallDropGuidedMode.IsActive)
            return;

        // Guided: show scene-authored ResultsScreen as-is (Simulation + Exit). Do not rebuild / inject.
        if (BallDropGuidedMode.IsActive)
        {
            gameObject.SetActive(true);
            Transform panel = transform.Find("ResultsPanel");
            if (panel != null)
                panel.gameObject.SetActive(true);
            return;
        }

        Transform resultsPanel = transform.Find("ResultsPanel");
        if (resultsPanel == null)
            resultsPanel = CreatePanel();
        resultsPanel.gameObject.SetActive(true);
        ResultsPanelStyle.FitPanel(resultsPanel, "BallDrop/ResultsPanel");
        ResultsPanelStyle.ClearValues(resultsPanel);

        ResultsPanelStyle.AddValue(resultsPanel, "Value_Interception", 0).text =
            report.interceptionRate.ToString("0") + "%";
        ResultsPanelStyle.AddValue(resultsPanel, "Value_Success", 1).text = report.success.ToString();
        ResultsPanelStyle.AddValue(resultsPanel, "Value_Fail", 2).text = report.fail.ToString();
        ResultsPanelStyle.AddValue(resultsPanel, "Value_AvgReaction", 3).text =
            report.averageReaction.ToString("0.0") + "s";
    }

    Transform CreatePanel()
    {
        GameObject panelObject = new GameObject("ResultsPanel");
        panelObject.transform.SetParent(transform, false);
        panelObject.AddComponent<UnityEngine.UI.Image>();
        ResultsPanelStyle.FitPanel(panelObject.transform, "BallDrop/ResultsPanel");
        return panelObject.transform;
    }
}
