#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Menu: LorR / Ball Drop / Validate Guided Phase I-IV</summary>
public static class BallDropGuidedPhaseSmokeTest
{
    [MenuItem("LorR/Ball Drop/Validate Guided Phase I-IV")]
    public static void Validate()
    {
        ValidateInternal(true);
    }

    static int ValidateInternal(bool dialog)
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
                ProgressionSessionContext.Set(ProgressionConfig.BallDrop, ProgressionConfig.ModeGuided, phase);
                Check(log, ref fails, BallDropPhaseConfig.ActivePhase == phase, "ActivePhase " + phase);
                BallDropGuidedBeat[] beats = BallDropGuidedBeats.ForPhase(phase);
                Check(log, ref fails, beats != null && beats.Length >= 3, "Beats Phase " + phase);
                bool hasCatch = false;
                bool hasWaitStart = false;
                bool hasGesture = false;
                bool hasHandDemo = false;
                if (beats != null)
                {
                    for (int i = 0; i < beats.Length; i++)
                    {
                        if (beats[i].kind == BallDropGuidedBeatKind.PlayerCatch)
                            hasCatch = true;
                        if (beats[i].kind == BallDropGuidedBeatKind.WaitStartButton)
                            hasWaitStart = true;
                        if (beats[i].kind == BallDropGuidedBeatKind.WaitGesture)
                            hasGesture = true;
                        if (beats[i].kind == BallDropGuidedBeatKind.HandDemo)
                            hasHandDemo = true;
                    }
                }

                Check(log, ref fails, hasCatch, "Phase " + phase + " has gated PlayerCatch");
                if (phase == 1)
                {
                    Check(log, ref fails, hasWaitStart, "Phase I has WaitStartButton");
                    Check(log, ref fails, hasGesture, "Phase I has WaitGesture");
                    Check(log, ref fails, hasHandDemo, "Phase I has HandDemo");
                }

                Check(log, ref fails,
                    BallDropGuidedDialogue.Welcome(phase).Contains("Ball Drop") ||
                    BallDropGuidedDialogue.Welcome(phase).Contains("interception") ||
                    BallDropGuidedDialogue.Welcome(phase).Contains("progress") ||
                    BallDropGuidedDialogue.Welcome(phase).Contains("advanced"),
                    "Flow welcome Phase " + phase);
            }

            Check(log, ref fails, BallDropPhaseConfig.Get(4).useDistractor, "Phase IV dual-task prompt enabled");

            Check(log, ref fails,
                File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "BallDrop", "BallDropGuidedLesson.cs"))),
                "GuidedLesson exists");

            string lesson = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Script",
                "BallDrop", "BallDropGuidedLesson.cs")));
            Check(log, ref fails, lesson.Contains("EndGuidedLessonShowResults"),
                "Guided ends with results (no practice round)");
            Check(log, ref fails, !lesson.Contains("StartGuidedPracticeAfterLesson"),
                "Guided does not call StartPractice");
            Check(log, ref fails, lesson.Contains("GuidedTeach.WaitUntilReady"),
                "Guided waits for approach / hand near");
            Check(log, ref fails, lesson.Contains("GuidedTeach.Highlight"),
                "Guided highlights the current object");

            string modeSelect = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets", "Scripts (Alyza)", "ModeSelectUI.cs")));
            Check(log, ref fails, modeSelect.Contains("GuidedSceneFromPending"), "ModeSelect loads Guided Ball Drop scene");
        }
        finally
        {
            ProgressionSessionContext.SelectedMode = prevMode;
            ProgressionSessionContext.SelectedModuleId = prevModule;
            ProgressionSessionContext.SelectedPhase = prevPhase;
        }

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[BallDropGuidedPhaseSmoke] " + summary + "\n" + log);
        if (dialog)
            EditorUtility.DisplayDialog("Ball Drop Guided Phase I–IV", summary + "\n\n" + log, "OK");
        return fails;
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
            fails++;
    }
}
#endif
