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
            "Phase IV = 45 + Flow button prompt distractor");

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
        Check(log, ref fails, typeof(BallDropControllerInput) != null,
            "Controller input type present");
        Check(log, ref fails, typeof(BallDropSpaceFix) != null, "Ball Drop space fix present");
        Check(log, ref fails,
            BallDropSpaceFix.ObjectiveBody.Contains("DROP POINTS") &&
            BallDropSpaceFix.ObjectiveBody.Contains("NON-DOMINANT HAND"),
            "Ball Drop objective explains drop points and non-dominant catch");
        Check(log, ref fails,
            BallDropPhaseConfig.Get(1).totalBalls == 30 &&
            Mathf.Approximately(BallDropPhaseConfig.Get(1).fallSpeedMin, 1.0f),
            "Phase I Unguided baseline stays 30 balls at 1.0 m/s");

        string sim = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath, "Scenes", "Scene Simulation", "Ball Drop.unity")));
        string guided = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath, "Scenes", "Scene Guided", "Guided Ball Drop.unity")));
        Check(log, ref fails, SceneHoopInactive(sim), "Simulation Ball Drop hoop inactive");
        Check(log, ref fails, SceneHoopInactive(guided), "Guided Ball Drop hoop inactive");
        Check(log, ref fails, sim.Contains("LOOK UP AT THE DROP POINTS ABOVE YOU"),
            "Simulation objective names the drop points");
        Check(log, ref fails, guided.Contains("LOOK UP AT THE DROP POINTS ABOVE YOU"),
            "Guided objective names the drop points");

        string builder = System.IO.File.ReadAllText(System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath, "Script", "Editor", "BallDropEnvironmentBuilder.cs")));
        Check(log, ref fails, !builder.Contains("new GameObject(\"Hoop\")"),
            "Environment builder no longer creates a hoop");

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[BallDropPhaseSmoke] " + summary + "\n" + log);
        if (dialog)
            EditorUtility.DisplayDialog("Ball Drop Phase I–IV", summary + "\n\n" + log, "OK");
        return fails;
    }

    static bool SceneHoopInactive(string sceneText)
    {
        int name = sceneText.IndexOf("m_Name: Hoop", System.StringComparison.Ordinal);
        if (name < 0)
            return true;
        int active = sceneText.IndexOf("m_IsActive:", name, System.StringComparison.Ordinal);
        if (active < 0)
            return false;
        int lineEnd = sceneText.IndexOf('\n', active);
        string line = lineEnd > active ? sceneText.Substring(active, lineEnd - active) : sceneText.Substring(active);
        return line.Contains("m_IsActive: 0");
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
