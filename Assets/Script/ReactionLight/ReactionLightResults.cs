using UnityEngine;
using UnityEngine.SceneManagement;

public struct SetRecord
{
    public int tier;
    public bool cleared;
    public float reaction;
}

public struct ReactionLightReport
{
    public float averageReactionMs;
    public float accuracy;
    public int correct;
    public int incorrect;
    public int missed;
}

public class ReactionLightResults : MonoBehaviour
{
    public void Show(ReactionLightReport report)
    {
        ProgressionSessionRecorder.Record(
            ProgressionConfig.ReactionLight,
            report.accuracy,
            new System.Collections.Generic.Dictionary<string, object>
            {
                { "accuracy", report.accuracy },
                { "averageReactionMs", report.averageReactionMs },
                { "correct", report.correct },
                { "incorrect", report.incorrect },
                { "missed", report.missed },
                { "phase", ReactionLightRound.Instance != null
                    ? ReactionLightRound.Instance.ActivePhase
                    : ReactionLightPhaseConfig.ActivePhase },
                { "mode", ReactionLightGuidedMode.IsActive
                    ? ProgressionConfig.ModeGuided
                    : ProgressionConfig.ModeUnguided }
            });

        // Legacy Guided-only scenes may skip UI when mode flag is off.
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !ReactionLightGuidedMode.IsActive)
            return;

        // Guided: show scene-authored ResultsScreen as-is (Simulation + Exit). Do not inject UI.
        if (ReactionLightGuidedMode.IsActive)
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
        ResultsPanelStyle.FitPanel(resultsPanel, "ReactionLight/ResultsPanel");
        ResultsPanelStyle.ClearValues(resultsPanel);

        ResultsPanelStyle.AddValue(resultsPanel, "Value_AvgReaction", 0).text =
            (report.averageReactionMs / 1000f).ToString("0.00") + " s";
        ResultsPanelStyle.AddValue(resultsPanel, "Value_Accuracy", 1).text =
            report.accuracy.ToString("0") + "%";
        ResultsPanelStyle.AddValue(resultsPanel, "Value_Correct", 2).text = report.correct.ToString();
        ResultsPanelStyle.AddValue(resultsPanel, "Value_Incorrect", 3).text = report.incorrect.ToString();
        ResultsPanelStyle.AddValue(resultsPanel, "Value_Missed", 4).text = report.missed.ToString();
    }

    Transform CreatePanel()
    {
        GameObject panelObject = new GameObject("ResultsPanel");
        panelObject.transform.SetParent(transform, false);
        panelObject.AddComponent<UnityEngine.UI.Image>();
        ResultsPanelStyle.FitPanel(panelObject.transform, "ReactionLight/ResultsPanel");
        return panelObject.transform;
    }
}
