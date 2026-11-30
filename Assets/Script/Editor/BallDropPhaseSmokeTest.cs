#if UNITY_EDITOR
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu: LorR / Ball Drop / Validate Phase I-IV
/// </summary>
public static class BallDropPhaseSmokeTest
{
    [MenuItem("LorR/Ball Drop/Validate Phase I-IV")]
    public static void Validate()
    {
        int fails = ValidateInternal(true);
        if (fails > 0)
            Debug.LogError("[BallDropPhaseSmoke] FAIL count=" + fails);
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

        for (int phase = 1; phase <= 4; phase++)
        {
            BallDropPhaseSettings s = BallDropPhaseConfig.Get(phase);
            Check(log, ref fails, s.phase == phase, "Phase " + phase + " settings.phase");
            Check(log, ref fails, s.totalBalls == s.setCount * s.trialsPerSet,
                "Phase " + phase + " total=" + s.totalBalls + " == " + s.setCount + "x" + s.trialsPerSet);
            Check(log, ref fails, s.fallSpeedMin > 0f && s.fallSpeedMax >= s.fallSpeedMin,
                "Phase " + phase + " fall speeds");
        }

        Check(log, ref fails, BallDropPhaseConfig.Get(1).totalBalls == 30 && !BallDropPhaseConfig.Get(1).useBallTypeRules,
            "Phase I = 30 basic catch");
        Check(log, ref fails, BallDropPhaseConfig.Get(2).totalBalls == 30 && Mathf.Approximately(BallDropPhaseConfig.Get(2).fallSpeedMin, 1.5f),
            "Phase II = 30 @ 1.5m/s");
        Check(log, ref fails, BallDropPhaseConfig.Get(3).totalBalls == 36 && BallDropPhaseConfig.Get(3).useBallTypeRules,
            "Phase III = 36 typed rules");
        Check(log, ref fails, BallDropPhaseConfig.Get(4).totalBalls == 45 && BallDropPhaseConfig.Get(4).useDistractor,
            "Phase IV = 45 + distractor");

        Check(log, ref fails,
            BallDropPhaseConfig.ActionFor(3, BallDropKind.Baseball, true) == BallDropAction.CatchTrigger,
            "Baseball → Trigger pinch");
        Check(log, ref fails,
            BallDropPhaseConfig.ActionFor(3, BallDropKind.Football, true) == BallDropAction.Deflect,
            "Football → Deflect");
        Check(log, ref fails,
            BallDropPhaseConfig.ActionFor(3, BallDropKind.VolleyballBasketball, true) == BallDropAction.CatchGrip,
            "Volleyball/Basketball → Grip catch");
        Check(log, ref fails,
            BallDropPhaseConfig.ClassifyTemplateName("Baseball") == BallDropKind.Baseball,
            "Classify Baseball");
        Check(log, ref fails,
            BallDropPhaseConfig.ClassifyTemplateName("Football") == BallDropKind.Football,
            "Classify Football");

        int prev = ProgressionSessionContext.SelectedPhase;
        try
        {
            for (int phase = 1; phase <= 4; phase++)
            {
                ProgressionSessionContext.Set(ProgressionConfig.BallDrop, ProgressionConfig.ModeUnguided, phase);
                Check(log, ref fails, BallDropPhaseConfig.ActivePhase == phase, "SelectedPhase " + phase);
            }
        }
        finally
        {
            ProgressionSessionContext.SelectedPhase = prev;
        }

        Check(log, ref fails, typeof(BallDropPhaseConfig) != null && typeof(BallDropSystem) != null,
            "BallDrop phase types present");
        Check(log, ref fails, typeof(BallDropDistractor) != null && typeof(BallDropControllerInput) != null,
            "Distractor + controller input types present");

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[BallDropPhaseSmoke] " + summary + "\n" + log);
        if (dialog)
            EditorUtility.DisplayDialog("Ball Drop Phase I–IV", summary + "\n\n" + log, "OK");
        return fails;
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
        {
            fails++;
            Debug.LogError("[BallDropPhaseSmoke] FAIL " + label);
        }
    }
}
#endif
