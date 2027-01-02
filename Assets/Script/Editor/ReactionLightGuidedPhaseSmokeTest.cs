#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Menu: LorR / Reaction Light / Validate Guided Phase I-IV</summary>
public static class ReactionLightGuidedPhaseSmokeTest
{
    [MenuItem("LorR/Reaction Light/Validate Guided Phase I-IV")]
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
                ProgressionSessionContext.Set(ProgressionConfig.ReactionLight, ProgressionConfig.ModeGuided, phase);
                Check(log, ref fails, ReactionLightPhaseConfig.ActivePhase == phase, "ActivePhase " + phase);
                ReactionLightGuidedBeat[] beats = ReactionLightGuidedBeats.ForPhase(phase);
                Check(log, ref fails, beats != null && beats.Length >= 6, "Beats Phase " + phase);

                bool hasFlash = false;
                bool hasHandDemo = false;
                bool hasWaitStart = false;
                bool hasGesture = false;
                if (beats != null)
                {
                    for (int i = 0; i < beats.Length; i++)
                    {
                        if (beats[i].kind == ReactionLightGuidedBeatKind.PlayerFlash)
                            hasFlash = true;
                        if (beats[i].kind == ReactionLightGuidedBeatKind.HandDemo)
                            hasHandDemo = true;
                        if (beats[i].kind == ReactionLightGuidedBeatKind.WaitStartButton)
                            hasWaitStart = true;
                        if (beats[i].kind == ReactionLightGuidedBeatKind.WaitGesture)
                            hasGesture = true;
                    }
                }

                Check(log, ref fails, hasGesture, "Phase " + phase + " has WaitGesture (controller poke teach)");
                Check(log, ref fails, hasFlash, "Phase " + phase + " has gated PlayerFlash");
                Check(log, ref fails, hasHandDemo, "Phase " + phase + " has HandDemo");
                Check(log, ref fails, hasWaitStart, "Phase " + phase + " has WaitStartButton");
                Check(log, ref fails,
                    !string.IsNullOrEmpty(ReactionLightGuidedDialogue.Welcome(phase)),
                    "Welcome Phase " + phase);
                Check(log, ref fails,
                    !string.IsNullOrEmpty(ReactionLightGuidedDialogue.TeachPoke(phase)),
                    "TeachPoke Phase " + phase);
                Check(log, ref fails,
                    ReactionLightGuidedDialogue.StartButtonNote.Contains("Press"),
                    "Start button note Phase " + phase);
                Check(log, ref fails,
                    ReactionLightGuidedDialogue.BallNote(ReactionLightInputNeed.Any).Contains("POKE"),
                    "BallNote Phase " + phase);
            }

            Check(log, ref fails,
                File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "ReactionLight",
                    "ReactionLightGuidedLesson.cs"))),
                "GuidedLesson exists");

            string lesson = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Script",
                "ReactionLight", "ReactionLightGuidedLesson.cs")));
            Check(log, ref fails, lesson.Contains("EndGuidedLessonShowResults"),
                "Guided ends with results (no practice round)");
            Check(log, ref fails, !lesson.Contains("EndGuidedLessonAndStartPractice"),
                "Guided does not call StartPractice");
            Check(log, ref fails, lesson.Contains("GuidedTeach.WaitUntilReady"),
                "Guided waits for approach / hand near");
            Check(log, ref fails, lesson.Contains("GuidedTeach.Highlight"),
                "Guided highlights the current object");

            string round = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Script",
                "ReactionLight", "ReactionLightRound.cs")));
            Check(log, ref fails, round.Contains("if (ReactionLightGuidedMode.IsActive)"),
                "Guided cannot start the Unguided timed Practice Set");
            Check(log, ref fails, round.Contains("ClearPlaceholderHud"),
                "Placeholder 9999 HUD is cleared");

            string modeSelect = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets", "Scripts (Alyza)", "ModeSelectUI.cs")));
            Check(log, ref fails, modeSelect.Contains("GuidedSceneFromPending"), "ModeSelect loads Guided Reaction Light scene");
        }
        finally
        {
            ProgressionSessionContext.SelectedMode = prevMode;
            ProgressionSessionContext.SelectedModuleId = prevModule;
            ProgressionSessionContext.SelectedPhase = prevPhase;
        }

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[ReactionLightGuidedPhaseSmoke] " + summary + "\n" + log);
        EditorUtility.DisplayDialog("Reaction Light Guided Phase I–IV", summary + "\n\n" + log, "OK");
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
            fails++;
    }
}
#endif
