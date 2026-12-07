#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>Menu: LorR / Object Placement / Validate Guided Phase I-IV</summary>
public static class ObjectPlacementGuidedPhaseSmokeTest
{
    const string FlagRelativePath = "Temp/RunObjectPlacementGuidedPhaseSmoke.flag";
    const string ResultRelativePath = "Temp/ObjectPlacementGuidedPhaseSmokeResult.txt";

    [InitializeOnLoadMethod]
    static void AutoRunIfFlagged()
    {
        string flag = Path.GetFullPath(Path.Combine(Application.dataPath, "..", FlagRelativePath));
        if (!File.Exists(flag))
            return;
        try { File.Delete(flag); } catch { /* continue */ }
        EditorApplication.delayCall += () => ValidateInternal(dialog: false, writeResultFile: true);
    }

    [MenuItem("LorR/Object Placement/Validate Guided Phase I-IV")]
    public static void Validate()
    {
        ValidateInternal(true, writeResultFile: true);
    }

    public static void ValidateBatch()
    {
        int fails = ValidateInternal(false, writeResultFile: true);
        EditorApplication.Exit(fails > 0 ? 1 : 0);
    }

    static int ValidateInternal(bool dialog, bool writeResultFile = false)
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
                ProgressionSessionContext.Set(
                    ProgressionConfig.ObjectPlacement,
                    ProgressionConfig.ModeGuided,
                    phase);

                Check(log, ref fails,
                    ProgressionConfig.IsGuided(ProgressionSessionContext.SelectedMode),
                    "SelectedMode Guided for Phase " + phase);
                Check(log, ref fails,
                    ObjectPlacementPhaseConfig.ActivePhase == phase,
                    "ActivePhase " + phase);
                ObjectPlacementPhaseSettings s = ObjectPlacementPhaseConfig.Get(phase);
                Check(log, ref fails, s.phase == phase, "Phase settings phase=" + phase);
                Check(log, ref fails, s.itemsPerSet == 10, "Phase " + phase + " itemsPerSet=10");
                Check(log, ref fails,
                    !string.IsNullOrEmpty(ObjectPlacementGuidedDialogue.Welcome(phase)),
                    "Guided welcome Phase " + phase);
                Check(log, ref fails,
                    !string.IsNullOrEmpty(ObjectPlacementGuidedDialogue.PracticePrompt(phase)),
                    "Guided practice prompt Phase " + phase);
                Check(log, ref fails,
                    ObjectPlacementGuidedDialogue.Completion(phase).Contains("Phase " + phase),
                    "Guided completion mentions Phase " + phase);

                ObjectPlacementGuidedBeat[] beats = ObjectPlacementGuidedBeats.ForPhase(phase);
                Check(log, ref fails, beats != null && beats.Length >= 4,
                    "Guided beat script Phase " + phase + " count=" + (beats != null ? beats.Length : 0));
                bool hasPlayerPlace = false;
                if (beats != null)
                {
                    for (int b = 0; b < beats.Length; b++)
                    {
                        if (beats[b].kind == ObjectPlacementGuidedBeatKind.PlayerPlace)
                            hasPlayerPlace = true;
                    }
                }

                Check(log, ref fails, hasPlayerPlace, "Guided Phase " + phase + " has gated PlayerPlace beat");
            }

            Check(log, ref fails,
                System.IO.File.Exists(
                    System.IO.Path.GetFullPath(
                        System.IO.Path.Combine(Application.dataPath, "Script", "ColorSort",
                            "ObjectPlacementGuidedLesson.cs"))),
                "GuidedLesson file exists");
            Check(log, ref fails,
                System.IO.File.Exists(
                    System.IO.Path.GetFullPath(
                        System.IO.Path.Combine(Application.dataPath, "Script", "ColorSort",
                            "ObjectPlacementGuidedBeats.cs"))),
                "GuidedBeats file exists");

            // ModeSelect same-scene rule for Color Sort.
            Check(log, ref fails,
                System.IO.File.ReadAllText(
                    System.IO.Path.GetFullPath(
                        System.IO.Path.Combine(Application.dataPath, "..",
                            "Assets", "Scripts (Alyza)", "ModeSelectUI.cs")))
                    .Contains("colorSortSameScene"),
                "ModeSelect Color Sort same-scene Guided");

            Check(log, ref fails,
                System.IO.File.Exists(
                    System.IO.Path.GetFullPath(
                        System.IO.Path.Combine(Application.dataPath, "Script", "ColorSort",
                            "ObjectPlacementGuidedCoach.cs"))),
                "GuidedCoach file exists");
            Check(log, ref fails,
                System.IO.File.Exists(
                    System.IO.Path.GetFullPath(
                        System.IO.Path.Combine(Application.dataPath, "Script", "ColorSort",
                            "ObjectPlacementGuidedDialogue.cs"))),
                "GuidedDialogue file exists");

            // Recorder prefers SelectedMode.
            string recorder = System.IO.File.ReadAllText(
                System.IO.Path.GetFullPath(
                    System.IO.Path.Combine(Application.dataPath, "..",
                        "Assets", "Scripts (Alyza)", "Progression", "ProgressionSessionRecorder.cs")));
            Check(log, ref fails,
                recorder.Contains("SelectedMode"),
                "ProgressionSessionRecorder uses SelectedMode");
        }
        finally
        {
            ProgressionSessionContext.SelectedMode = prevMode;
            ProgressionSessionContext.SelectedModuleId = prevModule;
            ProgressionSessionContext.SelectedPhase = prevPhase;
        }

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[ObjectPlacementGuidedPhaseSmoke] " + summary + "\n" + log);
        if (writeResultFile)
        {
            try
            {
                string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", ResultRelativePath));
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                File.WriteAllText(outPath, summary + "\n\n" + log);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[ObjectPlacementGuidedPhaseSmoke] result write failed: " + ex.Message);
            }
        }

        if (dialog)
            EditorUtility.DisplayDialog("Object Placement Guided Phase I–IV", summary + "\n\n" + log, "OK");
        return fails;
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
        {
            fails++;
            Debug.LogError("[ObjectPlacementGuidedPhaseSmoke] FAIL " + label);
        }
    }
}
#endif
