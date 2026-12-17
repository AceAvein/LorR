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
                Check(log, ref fails, beats != null && beats.Length >= 3, "Beats Phase " + phase);
                bool hasFlash = false;
                if (beats != null)
                {
                    for (int i = 0; i < beats.Length; i++)
                    {
                        if (beats[i].kind == ReactionLightGuidedBeatKind.PlayerFlash)
                            hasFlash = true;
                    }
                }

                Check(log, ref fails, hasFlash, "Phase " + phase + " has gated PlayerFlash");
                Check(log, ref fails,
                    ReactionLightGuidedDialogue.Welcome(phase).Contains("Reaction Light") ||
                    ReactionLightGuidedDialogue.Welcome(phase).Contains("lights") ||
                    ReactionLightGuidedDialogue.Welcome(phase).Contains("Good job") ||
                    ReactionLightGuidedDialogue.Welcome(phase).Contains("progress") ||
                    ReactionLightGuidedDialogue.Welcome(phase).Contains("challenging"),
                    "Flow welcome Phase " + phase);
            }

            Check(log, ref fails,
                File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "ReactionLight",
                    "ReactionLightGuidedLesson.cs"))),
                "GuidedLesson exists");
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
