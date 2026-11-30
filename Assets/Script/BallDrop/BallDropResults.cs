using TMPro;
using UnityEngine;

public class BallDropResults : MonoBehaviour
{
    TMP_Text interceptionRate;
    TMP_Text successCount;
    TMP_Text failCount;
    TMP_Text averageReaction;
    bool built;

    public void Show(BallDropReport report)
    {
        int distractorHits = BallDropRound.Instance != null ? BallDropRound.Instance.DistractorHits : 0;
        int distractorMisses = BallDropRound.Instance != null ? BallDropRound.Instance.DistractorMisses : 0;

        ProgressionSessionRecorder.Record(
            ProgressionConfig.BallDrop,
            report.interceptionRate,
            new System.Collections.Generic.Dictionary<string, object>
            {
                { "interceptionRate", report.interceptionRate },
                { "success", report.success },
                { "fail", report.fail },
                { "averageReaction", report.averageReaction },
                { "distractorHits", distractorHits },
                { "distractorMisses", distractorMisses },
                { "phase", BallDropRound.Instance != null ? BallDropRound.Instance.ActivePhase : BallDropPhaseConfig.ActivePhase },
                { "mode", BallDropGuidedMode.IsActive
                    ? ProgressionConfig.ModeGuided
                    : ProgressionConfig.ModeUnguided }
            });

        EnsureVisuals();

        interceptionRate.text = report.interceptionRate.ToString("0") + "%";
        successCount.text = report.success.ToString();
        failCount.text = report.fail.ToString();
        averageReaction.text = report.averageReaction.ToString("0.0") + "s";

        if (BallDropGuidedMode.IsActive)
            AppendGuidanceSummary(report);
    }

    void AppendGuidanceSummary(BallDropReport report)
    {
        Transform panel = transform.Find("ResultsPanel");
        if (panel == null)
            return;

        string summary = BallDropGuidedDialogue.GuidanceSummary(
            BallDropPhaseConfig.ActivePhase, report.interceptionRate);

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

    void EnsureVisuals()
    {
        if (built)
            return;

        built = true;
        HideOldLabel();

        Transform panel = transform.Find("ResultsPanel");
        if (panel == null)
            panel = CreatePanel();
        panel.gameObject.SetActive(true);
        ResultsPanelStyle.FitPanel(panel, "BallDrop/ResultsPanel");
        ResultsPanelStyle.ClearValues(panel);

        interceptionRate = ResultsPanelStyle.AddValue(panel, "Value_Interception", 0);
        successCount = ResultsPanelStyle.AddValue(panel, "Value_Success", 1);
        failCount = ResultsPanelStyle.AddValue(panel, "Value_Fail", 2);
        averageReaction = ResultsPanelStyle.AddValue(panel, "Value_AvgReaction", 3);
    }

    void HideOldLabel()
    {
        TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].gameObject.name == "Text_Results")
                labels[i].gameObject.SetActive(false);
        }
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
