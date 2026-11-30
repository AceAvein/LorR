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
