#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Validates Unguided Phase 1 Session 1 → local progress + calendar Done mark.
/// Uses an isolated smoke profileId and cleans PlayerPrefs afterward.
/// Menu: LorR / Progression / Validate Phase1 Session1 Calendar
/// Flag trigger (open Editor): write Temp/RunProgressionCalendarSmoke.flag then recompile.
/// </summary>
public static class ProgressionCalendarSessionSmokeTest
{
    const string SmokeProfileId = "lorr-smoke-phase1-session1";
    const string FlagRelativePath = "Temp/RunProgressionCalendarSmoke.flag";
    const string ResultRelativePath = "Temp/ProgressionCalendarSessionSmokeResult.txt";

    [InitializeOnLoadMethod]
    static void AutoRunIfFlagged()
    {
        string flag = FlagPath();
        if (!File.Exists(flag))
            return;

        try { File.Delete(flag); }
        catch { /* still attempt run */ }

        EditorApplication.delayCall += () =>
        {
            int fails = ValidateInternal(dialog: false, writeResultFile: true);
            Debug.Log("[ProgressionCalendarSessionSmoke] Auto-run finished fails=" + fails);
        };
    }

    [MenuItem("LorR/Progression/Validate Phase1 Session1 Calendar")]
    public static void Validate()
    {
        ValidateInternal(true, writeResultFile: true);
    }

    public static void ValidateBatch()
    {
        int fails = ValidateInternal(false, writeResultFile: true);
        EditorApplication.Exit(fails > 0 ? 1 : 0);
    }

    static string FlagPath() =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", FlagRelativePath));

    static string ResultPath() =>
        Path.GetFullPath(Path.Combine(Application.dataPath, "..", ResultRelativePath));

    static int ValidateInternal(bool dialog, bool writeResultFile = false)
    {
        StringBuilder log = new StringBuilder();
        int fails = 0;
        string today = ProgressionConfig.TodayManila();

        try
        {
            WipeSmokeProfile();

            // Seed local progress + clinic calendar (Phase 1 Session 1 = today).
            ProgressionService.SeedProfile(SmokeProfileId, pushToCloud: false);
            ClinicScheduleState schedule = ClinicScheduleService.EnsureSchedule(SmokeProfileId);
            Check(log, ref fails, schedule != null, "Clinic schedule seeded");

            for (int i = 0; i < ProgressionConfig.AllModules.Length; i++)
            {
                string moduleId = ProgressionConfig.AllModules[i];
                log.AppendLine("--- " + moduleId + " ---");

                ClinicDayPlan plan = ClinicScheduleService.GetModuleDayPlan(SmokeProfileId, moduleId, today);
                Check(log, ref fails,
                    plan != null &&
                    plan.type == (int)ClinicDayPlanType.Session &&
                    plan.phase == 1 &&
                    plan.slot == 1,
                    moduleId + " today planned Phase 1 Session 1");

                Check(log, ref fails, ProgressionConfig.RequiresGuidedBeforeUnguided(moduleId, 1),
                    moduleId + " Phase I requires Guided");
                Check(log, ref fails,
                    ProgressionConfig.RequiresGuidedBeforeUnguided(moduleId, 2) ==
                    !(moduleId == ProgressionConfig.BallDrop),
                    moduleId + " Phase II Guided-when-needed");
                Check(log, ref fails,
                    ProgressionConfig.RequiresGuidedBeforeUnguided(moduleId, 3) ==
                    !(moduleId == ProgressionConfig.ReactionLight),
                    moduleId + " Phase III Guided-when-needed");
                Check(log, ref fails, ProgressionConfig.RequiresGuidedBeforeUnguided(moduleId, 4),
                    moduleId + " Phase IV requires Guided");

                // Guided must NOT credit Session 1.
                bool guidedOk = ProgressionService.RecordSession(
                    SmokeProfileId,
                    moduleId,
                    1,
                    ProgressionConfig.ModeGuided,
                    100f,
                    SampleMetrics(moduleId),
                    out string guidedMsg,
                    out _);
                Check(log, ref fails, guidedOk, moduleId + " Guided record allowed (" + guidedMsg + ")");

                ModuleProgress afterGuided = ProgressionService.GetModule(SmokeProfileId, moduleId);
                int guidedSlots = CountCompletedSlots(afterGuided, 1);
                Check(log, ref fails, guidedSlots == 0, moduleId + " Guided did not credit Session 1");

                ClinicDayMark guidedMark = ClinicScheduleService.GetModuleMark(SmokeProfileId, moduleId, today);
                Check(log, ref fails,
                    guidedMark == ClinicDayMark.PlannedSession || guidedMark == ClinicDayMark.Today,
                    moduleId + " calendar still Planned after Guided (mark=" + guidedMark + ")");

                // Unguided finishes Phase 1 Session 1.
                bool unguidedOk = ProgressionService.RecordSession(
                    SmokeProfileId,
                    moduleId,
                    1,
                    ProgressionConfig.ModeUnguided,
                    100f,
                    SampleMetrics(moduleId),
                    out string unguidedMsg,
                    out bool unlocked);
                Check(log, ref fails, unguidedOk, moduleId + " Unguided Session 1 recorded (" + unguidedMsg + ")");
                Check(log, ref fails, !unlocked, moduleId + " Session 1 alone does not unlock Phase 2");

                ModuleProgress afterPlay = ProgressionService.GetModule(SmokeProfileId, moduleId);
                int slots = CountCompletedSlots(afterPlay, 1);
                Check(log, ref fails, slots == 1, moduleId + " completedSlots=1 (got " + slots + ")");

                bool playedToday = ClinicScheduleService.CollectModulePlayDates(SmokeProfileId, moduleId).Contains(today);
                Check(log, ref fails, playedToday, moduleId + " playDates contains today");

                ClinicDayMark doneMark = ClinicScheduleService.GetModuleMark(SmokeProfileId, moduleId, today);
                Check(log, ref fails,
                    doneMark == ClinicDayMark.CompletedOnPlan || doneMark == ClinicDayMark.CompletedEarly,
                    moduleId + " calendar Done mark (got " + doneMark + ")");

                // Same-day second Unguided must block.
                bool second = ProgressionService.RecordSession(
                    SmokeProfileId,
                    moduleId,
                    1,
                    ProgressionConfig.ModeUnguided,
                    100f,
                    SampleMetrics(moduleId),
                    out _,
                    out _);
                Check(log, ref fails, !second, moduleId + " second Unguided same day blocked");

                // Local persistence still present.
                ProfileProgressState reloaded = ProgressionService.Load(SmokeProfileId);
                ModuleProgress persisted = ModuleProgressUtil.GetOrCreateModule(reloaded, moduleId);
                Check(log, ref fails, CountCompletedSlots(persisted, 1) == 1,
                    moduleId + " local PlayerPrefs still has Session 1");
            }

            // Results screens all bridge through ProgressionSessionRecorder.
            Check(log, ref fails, ResultsBridgePresent("Assets/Script/ColorSort/ColorSortResults.cs"),
                "ColorSortResults → ProgressionSessionRecorder");
            Check(log, ref fails, ResultsBridgePresent("Assets/Script/BallDrop/BallDropResults.cs"),
                "BallDropResults → ProgressionSessionRecorder");
            Check(log, ref fails, ResultsBridgePresent("Assets/Script/PenTrace/ResultsScreen.cs"),
                "PenTrace ResultsScreen → ProgressionSessionRecorder");
            Check(log, ref fails, ResultsBridgePresent("Assets/Script/ReactionLight/ReactionLightResults.cs"),
                "ReactionLightResults → ProgressionSessionRecorder");
        }
        finally
        {
            WipeSmokeProfile();
        }

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[ProgressionCalendarSessionSmoke] " + summary + "\n" + log);
        if (writeResultFile)
        {
            try
            {
                string outPath = ResultPath();
                Directory.CreateDirectory(Path.GetDirectoryName(outPath));
                File.WriteAllText(outPath, summary + "\n\n" + log);
            }
            catch (System.Exception ex)
            {
                Debug.LogWarning("[ProgressionCalendarSessionSmoke] Could not write result file: " + ex.Message);
            }
        }

        if (dialog)
            EditorUtility.DisplayDialog("Phase 1 Session 1 Calendar", summary + "\n\n" + log, "OK");
        return fails;
    }

    static Dictionary<string, object> SampleMetrics(string moduleId)
    {
        return new Dictionary<string, object>
        {
            { "accuracy", 100f },
            { "completionTime", 15f },
            { "timeUsed", 15f },
            { "averageReactionMs", 240f },
            { "avgDeviationMm", 0.4f },
            { "maxDeviationMm", 0.7f },
            { "interceptionRate", 100f },
            { "correct", 30 },
            { "incorrect", 0 },
            { "missed", 0 },
            { "success", 30 },
            { "fail", 0 },
            { "patternsCompleted", 9 },
            { "patternTotal", 9 },
            { "moduleId", moduleId }
        };
    }

    static int CountCompletedSlots(ModuleProgress module, int phase)
    {
        if (module == null || module.phaseWeeks == null)
            return 0;

        phase = ProgressionConfig.ClampPhase(phase);
        int count = 0;
        for (int i = 0; i < module.phaseWeeks.Count; i++)
        {
            PhaseWeekProgress week = module.phaseWeeks[i];
            if (week == null || week.phase != phase || week.playDates == null)
                continue;
            count += week.playDates.Count;
        }

        return Mathf.Min(count, ProgressionConfig.MaxPlayDaysPerWeek);
    }

    static bool ResultsBridgePresent(string assetPath)
    {
        string full = System.IO.Path.GetFullPath(
            System.IO.Path.Combine(Application.dataPath, "..", assetPath.Replace('/', System.IO.Path.DirectorySeparatorChar)));
        if (!System.IO.File.Exists(full))
            return false;
        return System.IO.File.ReadAllText(full).Contains("ProgressionSessionRecorder.Record");
    }

    static void WipeSmokeProfile()
    {
        PlayerPrefs.DeleteKey("LorR.Progression." + SmokeProfileId);
        PlayerPrefs.DeleteKey("LorR.ClinicSchedule." + SmokeProfileId);
        PlayerPrefs.DeleteKey("LorR.Progression.CloudSeeded." + SmokeProfileId);
        PlayerPrefs.DeleteKey("LorR.Progression.CloudSeedVersion." + SmokeProfileId);
        PlayerPrefs.Save();
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
        {
            fails++;
            Debug.LogError("[ProgressionCalendarSessionSmoke] FAIL " + label);
        }
    }
}
#endif
