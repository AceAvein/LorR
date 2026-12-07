using TMPro;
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

        // Legacy Guided-only scenes may skip UI; same-scene Guided shows results + Guidance Summary.
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !ReactionLightGuidedMode.IsActive)
            return;

        Transform panel = transform.Find("ResultsPanel");
        if (panel == null)
            panel = CreatePanel();
        panel.gameObject.SetActive(true);
        // Match Ball Drop: center panel in ResultsScreen (scene had X offset).
        ResultsPanelStyle.FitPanel(panel, "ReactionLight/ResultsPanel");
        ResultsPanelStyle.ClearValues(panel);

        ResultsPanelStyle.AddValue(panel, "Value_AvgReaction", 0).text = report.averageReactionMs.ToString("0") + " ms";
        ResultsPanelStyle.AddValue(panel, "Value_Accuracy", 1).text = report.accuracy.ToString("0") + "%";
        ResultsPanelStyle.AddValue(panel, "Value_Correct", 2).text = report.correct.ToString();
        ResultsPanelStyle.AddValue(panel, "Value_Incorrect", 3).text = report.incorrect.ToString();
        ResultsPanelStyle.AddValue(panel, "Value_Missed", 4).text = report.missed.ToString();

        if (ReactionLightGuidedMode.IsActive)
            AppendGuidanceSummary(panel, report);
    }

    static void AppendGuidanceSummary(Transform panel, ReactionLightReport report)
    {
        string summary = ReactionLightGuidedDialogue.GuidanceSummary(
            ReactionLightPhaseConfig.ActivePhase, report.accuracy);

        GameObject go = new GameObject("Value_GuidanceSummary");
        go.transform.SetParent(panel, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.08f, 0.02f);
        rect.anchorMax = new Vector2(0.92f, 0.12f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null)
            text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        text.fontSize = 2.2f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.1f, 0.25f, 0.35f, 1f);
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        text.text = summary;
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
