#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Menu: LorR / Pen Trace / Validate Phase I-IV</summary>
public static class PenTracePhaseSmokeTest
{
    [MenuItem("LorR/Pen Trace/Validate Phase I-IV")]
    public static void Validate()
    {
        ValidateInternal(true);
    }

    public static void ValidateBatch()
    {
        int fails = ValidateInternal(false);
        EditorApplication.Exit(fails > 0 ? 1 : 0);
    }

    static int ValidateInternal(bool dialog)
    {
        StringBuilder log = new StringBuilder();
        int fails = 0;

        Check(log, ref fails, PenTraceBoards.SetCount == 3, "3 desks / sets");
        Check(log, ref fails, PenTraceBoards.PatternsPerSet == 3, "3 patterns per set");

        for (int phase = 1; phase <= 4; phase++)
        {
            PenTracePhaseSettings s = PenTracePhaseConfig.Get(phase);
            Check(log, ref fails, s.phase == phase, "Phase " + phase + " settings");
            Check(log, ref fails, s.guideWidth > 0f, "Phase " + phase + " width=" + s.guideWidth);

            List<PenTraceRecipe> a = new List<PenTraceRecipe>();
            List<PenTraceRecipe> b = new List<PenTraceRecipe>();
            List<PenTraceRecipe> c = new List<PenTraceRecipe>();
            PenTracePhaseConfig.BuildPhaseDeck(phase, a, b, c);
            Check(log, ref fails, a.Count == 3 && b.Count == 3 && c.Count == 3,
                "Phase " + phase + " deck 3+3+3 = " + a.Count + "/" + b.Count + "/" + c.Count);
        }

        Check(log, ref fails, PenTracePhaseConfig.Get(1).guideWidth > PenTracePhaseConfig.Get(4).guideWidth,
            "Phase I wider than Phase IV");
        Check(log, ref fails, Mathf.Approximately(PenTracePhaseConfig.Get(4).guideWidth, PenTracePhaseConfig.WidthPhaseIV),
            "Phase IV narrow width");

        int prev = ProgressionSessionContext.SelectedPhase;
        try
        {
            for (int phase = 1; phase <= 4; phase++)
            {
                ProgressionSessionContext.Set(ProgressionConfig.PenTrace, ProgressionConfig.ModeUnguided, phase);
                Check(log, ref fails, PenTracePhaseConfig.ActivePhase == phase, "SelectedPhase " + phase);
            }
        }
        finally
        {
            ProgressionSessionContext.SelectedPhase = prev;
        }

        Check(log, ref fails, typeof(PenTracePhaseConfig) != null, "PenTracePhaseConfig type");

        List<Vector3> guide = new List<Vector3>
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(0.20f, 0f, 0f)
        };
        List<Vector3> onLine = new List<Vector3>
        {
            new Vector3(0f, 0f, 0f),
            new Vector3(0.10f, 0f, 0f),
            new Vector3(0.20f, 0f, 0f)
        };
        PathManager.ScoreAgainstGuide(guide, onLine, PenTracePhaseConfig.WidthPhaseI,
            out float onAccuracy, out float onAvgMm, out float onMaxMm);
        Check(log, ref fails, onAccuracy >= 95f, "On-line accuracy " + onAccuracy.ToString("0.0"));
        Check(log, ref fails, onAvgMm < 1f, "On-line avg mm " + onAvgMm.ToString("0.00"));

        List<Vector3> offLine = new List<Vector3>
        {
            new Vector3(0f, 0f, 0.020f),
            new Vector3(0.10f, 0f, 0.020f),
            new Vector3(0.20f, 0f, 0.020f)
        };
        PathManager.ScoreAgainstGuide(guide, offLine, PenTracePhaseConfig.WidthPhaseIV,
            out float offAccuracy, out float offAvgMm, out float offMaxMm);
        Check(log, ref fails, offAccuracy < 50f, "20 mm off-line accuracy " + offAccuracy.ToString("0.0"));
        Check(log, ref fails, Mathf.Abs(offAvgMm - 20f) < 1.5f, "20 mm off-line avg mm " + offAvgMm.ToString("0.00"));
        Check(log, ref fails, offMaxMm >= 19f, "20 mm off-line max mm " + offMaxMm.ToString("0.00"));

        string pathSource = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath, "Script", "PenTrace", "PathManager.cs")));
        Check(log, ref fails, pathSource.Contains("ScoreAgainstGuide"), "Accuracy compares traced vs reference");
        Check(log, ref fails, pathSource.Contains("* 1000f"), "Deviation uses bible mm scale");
        Check(log, ref fails, !pathSource.Contains("return 0.045f"), "Guided follow window is not 45 mm");
        Check(log, ref fails, pathSource.Contains("GuidedOffPath"), "Guided off-path event exists");
        Check(log, ref fails, pathSource.Contains("ResetCurrentLine"), "Guided off-path resets the current line");

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[PenTracePhaseSmoke] " + summary + "\n" + log);
        if (dialog)
            EditorUtility.DisplayDialog("Pen Trace Phase I–IV", summary + "\n\n" + log, "OK");
        return fails;
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
        {
            fails++;
            Debug.LogError("[PenTracePhaseSmoke] FAIL " + label);
        }
    }
}
#endif
