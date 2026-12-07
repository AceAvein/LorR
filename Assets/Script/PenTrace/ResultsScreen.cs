using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public struct FinishedPattern
{
    public int tier;
    public float accuracy;
    public float avgDeviationMm;
    public float maxDeviationMm;
    public float seconds;
    public int starsGot;
    public int starsOnPattern;
}

public struct RoundReport
{
    public float avgDeviationMm;
    public float maxDeviationMm;
    public int patternsCompleted;
    public int patternTotal;
    public int timeUsed;
}

public class ResultsScreen : MonoBehaviour
{
    public Sprite panelSprite;

    TMP_Text avgDeviation;
    TMP_Text maxDeviation;
    TMP_Text pathCompletion;
    TMP_Text timeUsed;
    Transform valueRoot;
    bool built;

    void Awake()
    {
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !PenTraceGuidedMode.IsActive)
        {
            gameObject.SetActive(false);
            return;
        }

        EnsureVisuals();
        gameObject.SetActive(false);
    }

    public void Show(RoundReport report)
    {
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !PenTraceGuidedMode.IsActive)
            return;

        gameObject.SetActive(true);
        EnsureVisuals();

        if (avgDeviation != null)
            avgDeviation.text = report.avgDeviationMm.ToString("0.0") + " mm";
        if (maxDeviation != null)
            maxDeviation.text = report.maxDeviationMm.ToString("0.0") + " mm";
        if (pathCompletion != null)
            pathCompletion.text = report.patternsCompleted + " / " + report.patternTotal;
        if (timeUsed != null)
            timeUsed.text = report.timeUsed + "s";

        if (PenTraceGuidedMode.IsActive)
            AppendGuidanceSummary(report);

        float completionPct = report.patternTotal <= 0
            ? 0f
            : (100f * report.patternsCompleted / report.patternTotal);

        try
        {
            ProgressionSessionRecorder.Record(
                ProgressionConfig.PenTrace,
                completionPct,
                new System.Collections.Generic.Dictionary<string, object>
                {
                    { "avgDeviationMm", report.avgDeviationMm },
                    { "maxDeviationMm", report.maxDeviationMm },
                    { "patternsCompleted", report.patternsCompleted },
                    { "patternTotal", report.patternTotal },
                    { "timeUsed", report.timeUsed },
                    { "completionPct", completionPct },
                    { "phase", PenTracePhaseConfig.ActivePhase },
                    { "mode", PenTraceGuidedMode.IsActive
                        ? ProgressionConfig.ModeGuided
                        : ProgressionConfig.ModeUnguided }
                });
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("ResultsScreen: progression record failed: " + ex.Message);
        }
    }

    void AppendGuidanceSummary(RoundReport report)
    {
        if (valueRoot == null)
            return;

        Transform existing = valueRoot.Find("Value_GuidanceSummary");
        if (existing != null)
            Destroy(existing.gameObject);

        string summary = PenTraceGuidedDialogue.GuidanceSummary(
            PenTracePhaseConfig.ActivePhase, report.avgDeviationMm);

        GameObject go = new GameObject("Value_GuidanceSummary");
        go.transform.SetParent(valueRoot, false);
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
        HideOldLabels();
        valueRoot = transform.Find("ResultsPanel");
        if (valueRoot == null)
            valueRoot = transform;
        valueRoot.gameObject.SetActive(true);
        ResultsPanelStyle.FitPanel(valueRoot, "PenTrace/ResultsPanel", panelSprite);
        ResultsPanelStyle.ClearValues(valueRoot);

        avgDeviation = ResultsPanelStyle.AddValue(valueRoot, "Value_AvgDeviation", 0);
        maxDeviation = ResultsPanelStyle.AddValue(valueRoot, "Value_MaxDeviation", 1);
        pathCompletion = ResultsPanelStyle.AddValue(valueRoot, "Value_PathCompletion", 2);
        timeUsed = ResultsPanelStyle.AddValue(valueRoot, "Value_Time", 3);
    }

    void HideOldLabels()
    {
        TMP_Text[] labels = GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < labels.Length; i++)
        {
            string name = labels[i].gameObject.name;
            if (name == "Text_TimesUp" || name == "Text_Accuracy")
                labels[i].gameObject.SetActive(false);
        }
    }
}
