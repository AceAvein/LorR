#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Menu: LorR / Pen Trace / Validate Guided Phase I-IV</summary>
public static class PenTraceGuidedPhaseSmokeTest
{
    [MenuItem("LorR/Pen Trace/Validate Guided Phase I-IV")]
    public static void Validate()
    {
        StringBuilder log = new StringBuilder();
        int fails = 0;
        string prevMode = ProgressionSessionContext.SelectedMode;
        string prevModule = ProgressionSessionContext.SelectedModuleId;
        int prevPhase = ProgressionSessionContext.SelectedPhase;

        try
        {
            for (int phase = 1; phase <= 4; phase++)
            {
                ProgressionSessionContext.Set(ProgressionConfig.PenTrace, ProgressionConfig.ModeGuided, phase);
                Check(log, ref fails, PenTracePhaseConfig.ActivePhase == phase, "ActivePhase " + phase);
                PenTraceGuidedBeat[] beats = PenTraceGuidedBeats.ForPhase(phase);
                Check(log, ref fails, beats != null && beats.Length >= 3, "Beats Phase " + phase);
                bool hasTrace = false;
                bool hasTrigger = false;
                if (beats != null)
                {
                    for (int i = 0; i < beats.Length; i++)
                    {
                        if (beats[i].kind == PenTraceGuidedBeatKind.PlayerTrace)
                            hasTrace = true;
                        if (beats[i].kind == PenTraceGuidedBeatKind.TriggerDemo)
                            hasTrigger = true;
                    }
                }

                Check(log, ref fails, hasTrace, "Phase " + phase + " has gated PlayerTrace");
                Check(log, ref fails, hasTrigger, "Phase " + phase + " has TriggerDemo");
                Check(log, ref fails,
                    PenTraceGuidedDialogue.GuidanceSummary(phase, 2.5f).Contains("Guidance Summary"),
                    "GuidanceSummary Phase " + phase);
                Check(log, ref fails,
                    PenTraceGuidedDialogue.Welcome(1).Contains("Pen Tracing station"),
                    "Flow Pen Trace welcome");
            }

            Check(log, ref fails,
                File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "PenTrace",
                    "PenTraceGuidedLesson.cs"))),
                "GuidedLesson exists");
            string modeSelect = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets", "Scripts (Alyza)", "ModeSelectUI.cs")));
            Check(log, ref fails, modeSelect.Contains("GuidedSceneFromPending"), "ModeSelect loads Guided Pen Trace scene");
        }
        finally
        {
            ProgressionSessionContext.SelectedMode = prevMode;
            ProgressionSessionContext.SelectedModuleId = prevModule;
            ProgressionSessionContext.SelectedPhase = prevPhase;
        }

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[PenTraceGuidedPhaseSmoke] " + summary + "\n" + log);
        EditorUtility.DisplayDialog("Pen Trace Guided Phase I–IV", summary + "\n\n" + log, "OK");
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
            fails++;
    }
}
#endif
