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
                    ObjectPlacementGuidedDialogue.Completion(phase).Contains("guided Object Placement"),
                    "Guided completion Flow line Phase " + phase);

                ObjectPlacementGuidedBeat[] beats = ObjectPlacementGuidedBeats.ForPhase(phase);
                Check(log, ref fails, beats != null && beats.Length >= 4,
                    "Guided beat script Phase " + phase + " count=" + (beats != null ? beats.Length : 0));
                bool hasPlayerPlace = false;
                bool hasWaitStart = false;
                bool hasGesture = false;
                bool hasHandDemo = false;
                bool hasBoxDelivery = false;
                if (beats != null)
                {
                    for (int b = 0; b < beats.Length; b++)
                    {
                        if (beats[b].kind == ObjectPlacementGuidedBeatKind.PlayerPlace)
                            hasPlayerPlace = true;
                        if (beats[b].kind == ObjectPlacementGuidedBeatKind.WaitStartButton)
                            hasWaitStart = true;
                        if (beats[b].kind == ObjectPlacementGuidedBeatKind.WaitGesture)
                            hasGesture = true;
                        if (beats[b].kind == ObjectPlacementGuidedBeatKind.HandDemo)
                            hasHandDemo = true;
                        if (beats[b].kind == ObjectPlacementGuidedBeatKind.PlayerBoxDelivery)
                            hasBoxDelivery = true;
                    }
                }

                Check(log, ref fails, hasPlayerPlace, "Guided Phase " + phase + " has gated PlayerPlace beat");
                if (phase == 1)
                {
                    Check(log, ref fails, hasWaitStart, "Phase I has WaitStartButton");
                    Check(log, ref fails, hasGesture, "Phase I has WaitGesture");
                    Check(log, ref fails, hasHandDemo, "Phase I has HandDemo");
                    Check(log, ref fails, hasBoxDelivery, "Phase I has PlayerBoxDelivery");
                }
            }

            string lessonPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "ColorSort",
                "ObjectPlacementGuidedLesson.cs"));
            Check(log, ref fails, File.Exists(lessonPath), "GuidedLesson file exists");
            string lesson = File.ReadAllText(lessonPath);
            Check(log, ref fails, lesson.Contains("EndGuidedLessonShowResults"),
                "Guided ends with results (no practice round)");
            Check(log, ref fails, !lesson.Contains("EndGuidedLessonAndStartPractice"),
                "Guided does not call StartPractice");
            Check(log, ref fails, lesson.Contains("GuidedTeach.WaitUntilReady"),
                "Guided waits for approach / hand near");
            Check(log, ref fails, lesson.Contains("GuidedTeach.Highlight"),
                "Guided highlights the current object");
            Check(log, ref fails, lesson.Contains("WaitGesture") || lesson.Contains("WaitForControllerGesture"),
                "Guided lesson waits for controller gestures");
            Check(log, ref fails, lesson.Contains("WaitForStartButtonPress") || lesson.Contains("WaitStartButton"),
                "Guided lesson waits for Start button");
            Check(log, ref fails, lesson.Contains("PlayPhase1Demo") || lesson.Contains("ObjectPlacementGuidedDemo"),
                "Guided lesson runs visual demo");
            Check(log, ref fails, lesson.Contains("GuidedBeginAwaitBoxDelivery") || lesson.Contains("PlayerBoxDelivery"),
                "Guided lesson waits for box delivery");
            Check(log, ref fails, !lesson.Contains("SetScreenText(TrimScreen"),
                "Guided Speak does not mirror dialogue to station screen");
            Check(log, ref fails,
                File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "ColorSort",
                    "ObjectPlacementGuidedDemo.cs"))),
                "GuidedDemo file exists");

            string coach = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Script",
                "ColorSort", "ObjectPlacementGuidedCoach.cs")));
            Check(log, ref fails, !coach.Contains("StartCoroutine(PlacePlayerAtPracticeStand"),
                "Guided coach does not teleport player at start");

            Check(log, ref fails,
                File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "ColorSort",
                    "ObjectPlacementGuidedBeats.cs"))),
                "GuidedBeats file exists");

            string roundPath = Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "ColorSort",
                "ObjectPlacementPhaseIRound.cs"));
            string round = File.ReadAllText(roundPath);
            Check(log, ref fails, round.Contains("EndGuidedLessonShowResults"),
                "PhaseIRound EndGuidedLessonShowResults");
            Check(log, ref fails, round.Contains("GuidedBeginAwaitStartButton"),
                "PhaseIRound GuidedBeginAwaitStartButton");
            Check(log, ref fails, round.Contains("GuidedBeginAwaitGesture"),
                "PhaseIRound GuidedBeginAwaitGesture");
            Check(log, ref fails, round.Contains("SetPressHereVisible"),
                "PhaseIRound SetPressHereVisible");

            string results = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Script",
                "ColorSort", "ColorSortResults.cs")));
            Check(log, ref fails, results.Contains("Value_Accuracy") && results.Contains("AppendGuidanceSummary"),
                "ColorSortResults Guided fills metrics and keeps Guidance Summary");

            string conveyor = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "Script",
                "ColorSort", "ObjectPlacementConveyorController.cs")));
            Check(log, ref fails, conveyor.Contains("GuidedAwaitingStartButton"),
                "Conveyor Start gated for Guided");

            Check(log, ref fails,
                File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                    "Assets", "Scripts (Alyza)", "ModeSelectUI.cs")))
                    .Contains("GuidedSceneFromPending"),
                "ModeSelect loads Guided Color Sort scene");

            Check(log, ref fails,
                File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "ColorSort",
                    "ObjectPlacementGuidedCoach.cs"))),
                "GuidedCoach file exists");
            Check(log, ref fails,
                File.Exists(Path.GetFullPath(Path.Combine(Application.dataPath, "Script", "ColorSort",
                    "ObjectPlacementGuidedDialogue.cs"))),
                "GuidedDialogue file exists");

            string recorder = File.ReadAllText(Path.GetFullPath(Path.Combine(Application.dataPath, "..",
                "Assets", "Scripts (Alyza)", "Progression", "ProgressionSessionRecorder.cs")));
            Check(log, ref fails, recorder.Contains("SelectedMode"),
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
