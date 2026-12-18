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

        if (!PenTraceGuidedMode.IsActive)
            EnsureVisuals();
        gameObject.SetActive(false);
    }

    public void Show(RoundReport report)
    {
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !PenTraceGuidedMode.IsActive)
            return;

        // Guided: show scene-authored ResultsScreen as-is (Simulation + Exit). Do not rebuild / inject.
        if (PenTraceGuidedMode.IsActive)
        {
            gameObject.SetActive(true);
            Transform panel = transform.Find("ResultsPanel");
            if (panel != null)
                panel.gameObject.SetActive(true);

            float completionPct = report.patternTotal <= 0
                ? 100f
                : (100f * report.patternsCompleted / Mathf.Max(1, report.patternTotal));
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
                        { "mode", ProgressionConfig.ModeGuided }
                    });
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("ResultsScreen: progression record failed: " + ex.Message);
            }

            return;
        }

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

        float unguidedPct = report.patternTotal <= 0
            ? 0f
            : (100f * report.patternsCompleted / report.patternTotal);

        try
        {
            ProgressionSessionRecorder.Record(
                ProgressionConfig.PenTrace,
                unguidedPct,
                new System.Collections.Generic.Dictionary<string, object>
                {
                    { "avgDeviationMm", report.avgDeviationMm },
                    { "maxDeviationMm", report.maxDeviationMm },
                    { "patternsCompleted", report.patternsCompleted },
                    { "patternTotal", report.patternTotal },
                    { "timeUsed", report.timeUsed },
                    { "completionPct", unguidedPct },
                    { "phase", PenTracePhaseConfig.ActivePhase },
                    { "mode", ProgressionConfig.ModeUnguided }
                });
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("ResultsScreen: progression record failed: " + ex.Message);
        }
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
