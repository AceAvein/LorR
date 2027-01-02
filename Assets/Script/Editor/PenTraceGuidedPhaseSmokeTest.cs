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
                bool hasPenDemo = false;
                bool hasWaitTable = false;
                bool hasDrawDemo = false;
                bool hasWaitPen = false;
                if (beats != null)
                {
                    for (int i = 0; i < beats.Length; i++)
                    {
                        if (beats[i].kind == PenTraceGuidedBeatKind.PlayerTrace)
                            hasTrace = true;
                        if (beats[i].kind == PenTraceGuidedBeatKind.TriggerDemo)
                            hasTrigger = true;
                        if (beats[i].kind == PenTraceGuidedBeatKind.PenSelectDemo)
                            hasPenDemo = true;
                        if (beats[i].kind == PenTraceGuidedBeatKind.WaitNearTable)
                            hasWaitTable = true;
                        if (beats[i].kind == PenTraceGuidedBeatKind.DrawDemo)
                            hasDrawDemo = true;
                        if (beats[i].kind == PenTraceGuidedBeatKind.WaitPenPickup)
                            hasWaitPen = true;
                    }
                }

                Check(log, ref fails, hasTrace, "Phase " + phase + " has gated PlayerTrace");
                if (phase == 1)
                {
                    Check(log, ref fails, hasPenDemo, "Phase I has PenSelectDemo");
                    Check(log, ref fails, hasWaitTable, "Phase I has WaitNearTable");
                    Check(log, ref fails, hasDrawDemo, "Phase I has DrawDemo");
                    Check(log, ref fails, hasWaitPen, "Phase I has WaitPenPickup");
                }
                else
                {
                    Check(log, ref fails, hasTrigger, "Phase " + phase + " has TriggerDemo");
                }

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

            string lesson = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Script",
                "PenTrace", "PenTraceGuidedLesson.cs")));
            Check(log, ref fails, lesson.Contains("EndGuidedLessonShowResults"),
                "Guided ends with results (no practice round)");
            Check(log, ref fails, !lesson.Contains("EndGuidedLessonAndStartPractice"),
                "Guided does not call StartPractice");
            Check(log, ref fails, !lesson.Contains("PlaceAtDesk"),
                "Guided does not teleport to desk (player walks to Table 1)");
            Check(log, ref fails, lesson.Contains("GuidedTeach.WaitUntilReady"),
                "Guided waits for approach / hand near");
            Check(log, ref fails, lesson.Contains("GuidedTeach.Highlight"),
                "Guided highlights pens / board");
            Check(log, ref fails, lesson.Contains("GuidedOffPath"),
                "Guided listens for off-path");
            Check(log, ref fails, lesson.Contains("PlayObserve"),
                "NPC observes while giving retry feedback");
            Check(log, ref fails, lesson.Contains("OutsidePath") && lesson.Contains("OutsideCurve"),
                "NPC uses existing incorrect / retry lines");
            Check(log, ref fails, lesson.Contains("lastTraceScore >= beat.minScore"),
                "Failed Practice Set trace is repeated");
            Check(log, ref fails, lesson.Contains("CommitCurrentPattern"),
                "Only a successful Practice Set trace is kept");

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
