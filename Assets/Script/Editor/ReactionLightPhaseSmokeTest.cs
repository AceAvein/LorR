#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Menu: LorR / Reaction Light / Validate Phase I-IV</summary>
public static class ReactionLightPhaseSmokeTest
{
    [MenuItem("LorR/Reaction Light/Validate Phase I-IV")]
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

        Check(log, ref fails, Mathf.Approximately(ReactionLightPhaseConfig.Get(1).flashIntervalSec, 3f), "Phase I flash 3.0s");
        Check(log, ref fails, ReactionLightPhaseConfig.Get(1).setDurationSec == 30f && ReactionLightPhaseConfig.Get(1).setCount == 3, "Phase I 3×30s");
        Check(log, ref fails, Mathf.Approximately(ReactionLightPhaseConfig.Get(2).flashIntervalSec, 1.5f), "Phase II flash 1.5s");
        Check(log, ref fails, ReactionLightPhaseConfig.Get(2).mode == ReactionLightRuleMode.TwoColor, "Phase II TwoColor");
        Check(log, ref fails, ReactionLightPhaseConfig.Get(2).setDurationSec == 45f && ReactionLightPhaseConfig.Get(2).setCount == 3, "Phase II 3×45s");
        Check(log, ref fails, Mathf.Approximately(ReactionLightPhaseConfig.Get(3).flashIntervalSec, 0.8f), "Phase III flash 0.8s");
        Check(log, ref fails, ReactionLightPhaseConfig.Get(3).mode == ReactionLightRuleMode.MultiAssign, "Phase III MultiAssign");
        Check(log, ref fails, ReactionLightPhaseConfig.Get(3).setDurationSec == 60f && ReactionLightPhaseConfig.Get(3).setCount == 3, "Phase III 3×60s");
        Check(log, ref fails, Mathf.Approximately(ReactionLightPhaseConfig.Get(4).flashIntervalSec, 0.5f), "Phase IV flash 0.5s");
        Check(log, ref fails, ReactionLightPhaseConfig.Get(4).mode == ReactionLightRuleMode.ColorPosition, "Phase IV ColorPosition");
        Check(log, ref fails, ReactionLightPhaseConfig.Get(4).setDurationSec == 90f, "Phase IV 3×90s");

        Check(log, ref fails,
            ReactionLightPhaseConfig.ResolveColorPosition(true, true) == ReactionLightInputNeed.Trigger,
            "Blue+Left → Trigger");
        Check(log, ref fails,
            ReactionLightPhaseConfig.ResolveColorPosition(true, false) == ReactionLightInputNeed.Grip,
            "Blue+Right → Grip");
        Check(log, ref fails,
            ReactionLightPhaseConfig.ResolveColorPosition(false, true) == ReactionLightInputNeed.Grip,
            "Green+Left → Grip");
        Check(log, ref fails,
            ReactionLightPhaseConfig.ResolveColorPosition(false, false) == ReactionLightInputNeed.Trigger,
            "Green+Right → Trigger");

        int prev = ProgressionSessionContext.SelectedPhase;
        try
        {
            for (int phase = 1; phase <= 4; phase++)
            {
                ProgressionSessionContext.Set(ProgressionConfig.ReactionLight, ProgressionConfig.ModeUnguided, phase);
                Check(log, ref fails, ReactionLightPhaseConfig.ActivePhase == phase, "SelectedPhase " + phase);
                float total = ReactionLightPhaseConfig.TotalRoundSeconds(ReactionLightPhaseConfig.Get(phase));
                Check(log, ref fails, total > 0f, "Phase " + phase + " total seconds=" + total);
            }
        }
        finally
        {
            ProgressionSessionContext.SelectedPhase = prev;
        }

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[ReactionLightPhaseSmoke] " + summary + "\n" + log);
        if (dialog)
            EditorUtility.DisplayDialog("Reaction Light Phase I–IV", summary + "\n\n" + log, "OK");
        return fails;
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
        {
            fails++;
            Debug.LogError("[ReactionLightPhaseSmoke] FAIL " + label);
        }
    }
}
#endif
