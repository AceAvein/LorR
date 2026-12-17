using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Per-module adaptive clinic calendar: P-R-P-R-P-R-P seed, replans after each play
/// (including play-on-rest → that day becomes a session and future days shift).
/// Local-first; Firebase sync when online.
/// </summary>
public static class ClinicScheduleService
{
    const string PrefsPrefix = "LorR.ClinicSchedule.";

    // In-memory cache — Quest UI reads this; never re-parse JSON / reconcile on every tap.
    static string memProfileId;
    static ClinicScheduleState memState;
    static HashSet<string> memPlayDates;
    static Dictionary<string, HashSet<string>> memModulePlayDates;
    static string memMonthKey;
    static Dictionary<string, ClinicDayMark> memMonthMarks;

    public static void InvalidateMemoryCache(string profileId = null)
    {
        if (!string.IsNullOrEmpty(profileId) &&
            !string.IsNullOrEmpty(memProfileId) &&
            !string.Equals(memProfileId, profileId, StringComparison.Ordinal))
            return;

        memProfileId = null;
        memState = null;
        memPlayDates = null;
        memModulePlayDates = null;
        memMonthKey = null;
        memMonthMarks = null;
    }

    public static void InvalidatePlayDateCache(string profileId = null)
    {
        if (!string.IsNullOrEmpty(profileId) &&
            !string.IsNullOrEmpty(memProfileId) &&
            !string.Equals(memProfileId, profileId, StringComparison.Ordinal))
            return;

        // Keep memState — drop derived maps only. Next EnsurePlayDateCaches rebuilds cheaply
        // (SaveLocal must not run EnsureSchedule / ProcessPastMisses).
        memPlayDates = null;
        memModulePlayDates = null;
        memMonthKey = null;
        memMonthMarks = null;
    }

    static void BindMemory(ClinicScheduleState state)
    {
        if (state == null || string.IsNullOrEmpty(state.profileId))
            return;

        memProfileId = state.profileId;
        memState = state;
        memPlayDates = null;
        memModulePlayDates = null;
        memMonthKey = null;
        memMonthMarks = null;
    }

    /// <summary>
    /// Heavy warm once (profile select / preload). UI taps use cached reads after this.
    /// If schedule RAM is already bound, only rebuilds play-date maps (cheap).
    /// </summary>
    public static void WarmCache(string profileId)
    {
        if (string.IsNullOrEmpty(profileId))
            return;

        if (memState != null && string.Equals(memProfileId, profileId, StringComparison.Ordinal))
        {
            EnsurePlayDateCaches(profileId);
            return;
        }

        EnsureSchedule(profileId, pushToCloud: false);
        RebuildPlayDateCaches(profileId);
    }

    /// <summary>Cheap: rebuild play-date / month maps if missing. Never runs ProcessPastMisses.</summary>
    public static void EnsurePlayDateCaches(string profileId)
    {
        if (string.IsNullOrEmpty(profileId))
            return;

        if (memState == null || !string.Equals(memProfileId, profileId, StringComparison.Ordinal))
        {
            GetCachedState(profileId);
        }

        if (memPlayDates == null || memModulePlayDates == null)
            RebuildPlayDateCaches(profileId);
    }

    static void RebuildPlayDateCaches(string profileId)
    {
        if (string.IsNullOrEmpty(profileId))
            return;

        memPlayDates = BuildAllPlayDates(profileId);
        memModulePlayDates = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        for (int i = 0; i < ProgressionConfig.AllModules.Length; i++)
        {
            string moduleId = ProgressionConfig.AllModules[i];
            memModulePlayDates[moduleId] = BuildModulePlayDates(profileId, moduleId);
        }

        memMonthKey = null;
        memMonthMarks = null;
    }

    /// <summary>Read-only schedule for UI. Does not run ProcessPastMisses / cloud push.</summary>
    public static ClinicScheduleState GetCachedState(string profileId)
    {
        if (string.IsNullOrEmpty(profileId))
            return null;

        if (memState != null && string.Equals(memProfileId, profileId, StringComparison.Ordinal))
            return memState;

        string key = PrefsPrefix + profileId;
        if (PlayerPrefs.HasKey(key))
        {
            try
            {
                ClinicScheduleState state = JsonUtility.FromJson<ClinicScheduleState>(PlayerPrefs.GetString(key));
                if (state != null)
                {
                    state.profileId = profileId;
                    MigrateToPerModuleIfNeeded(state);
                    EnsureAllModuleSchedules(state);
                    BindMemory(state);
                    return state;
                }
            }
            catch
            {
                // fall through
            }
        }

        return EnsureSchedule(profileId, pushToCloud: false);
    }

    public static ClinicScheduleState Load(string profileId)
    {
        return GetCachedState(profileId) ?? EnsureSchedule(profileId, pushToCloud: false);
    }

    public static void Save(ClinicScheduleState state)
    {
        if (state == null || string.IsNullOrEmpty(state.profileId))
            return;

        state.schemaVersion = ClinicScheduleState.CurrentSchema;
        BindMemory(state);
        PlayerPrefs.SetString(PrefsPrefix + state.profileId, JsonUtility.ToJson(state));
        PlayerPrefs.Save();
        // Schedule structure changed — play-date marks may still be valid, month marks not.
        memMonthKey = null;
        memMonthMarks = null;
    }

    /// <param name="pushToCloud">
    /// False for UI open paths (calendar / today notif) so taps stay smooth; push later if needed.
    /// </param>
    public static ClinicScheduleState EnsureSchedule(string profileId, bool pushToCloud = true)
    {
        if (string.IsNullOrEmpty(profileId))
            return null;

        string key = PrefsPrefix + profileId;
        if (PlayerPrefs.HasKey(key))
        {
            try
            {
                ClinicScheduleState existing = JsonUtility.FromJson<ClinicScheduleState>(PlayerPrefs.GetString(key));
                if (existing != null)
                {
                    existing.profileId = profileId;
                    MigrateToPerModuleIfNeeded(existing);
                    bool changed = EnsureAllModuleSchedules(existing);
                    changed |= ReconcileFromProgress(existing);
                    changed |= ProcessPastMisses(existing);
                    if (changed)
                    {
                        Save(existing);
                        if (pushToCloud)
                            FirebaseProfileSync.PushClinicSchedule(existing);
                    }
                    else
                    {
                        BindMemory(existing);
                    }

                    RebuildPlayDateCaches(profileId);
                    return existing;
                }
            }
            catch { /* rebuild */ }
        }

        string start = ProgressionConfig.TodayManila();
        var state = new ClinicScheduleState
        {
            profileId = profileId,
            trainingStartDate = start,
            schemaVersion = ClinicScheduleState.CurrentSchema,
            days = new List<ClinicDayPlan>(),
            modules = new List<ModuleClinicSchedule>()
        };
        EnsureAllModuleSchedules(state);
        ReconcileFromProgress(state);
        ProcessPastMisses(state);
        Save(state);
        RebuildPlayDateCaches(profileId);
        if (pushToCloud)
            FirebaseProfileSync.PushClinicSchedule(state);
        Debug.Log("[ClinicSchedule] Seeded per-module Phases 1–4 from " + start + " for " + profileId);
        return state;
    }

    /// <summary>
    /// For each module: past planned sessions with no play → Missed + shift same session to next day.
    /// Runs inside EnsureSchedule (calendar open / day rollover).
    /// </summary>
    public static void ProcessPastMisses(string profileId)
    {
        EnsureSchedule(profileId);
    }

    static bool ProcessPastMisses(ClinicScheduleState state)
    {
        if (state == null || state.modules == null || string.IsNullOrEmpty(state.profileId))
            return false;

        string today = ProgressionConfig.TodayManila();
        bool changed = false;

        for (int m = 0; m < state.modules.Count; m++)
        {
            ModuleClinicSchedule mod = state.modules[m];
            if (mod == null || string.IsNullOrEmpty(mod.moduleId) || mod.days == null)
                continue;

            // Rest days must never carry a Missed flag.
            for (int d = 0; d < mod.days.Count; d++)
            {
                ClinicDayPlan day = mod.days[d];
                if (day == null || !day.missed)
                    continue;
                if (day.type != (int)ClinicDayPlanType.Rest)
                    continue;
                day.missed = false;
                changed = true;
            }

            // Old miss replan put Session on the next calendar day (Rest). Undo that.
            changed |= RepairMissedRestDays(mod);

            // Loop: each miss mutates future days, so always take the earliest remaining miss.
            int guard = 0;
            while (guard++ < 32)
            {
                ClinicDayPlan miss = FindEarliestUnprocessedMiss(state.profileId, mod, today);
                if (miss == null)
                    break;

                int phase = ProgressionConfig.ClampPhase(miss.phase);
                int slot = Math.Max(1, miss.slot);
                ClinicScheduleUtil.ReplanAfterMiss(mod, miss.date, phase, slot);
                ClinicScheduleUtil.RebuildLaterPhases(mod, phase);
                changed = true;
                Debug.Log("[ClinicSchedule] Missed " + mod.moduleId + " " + miss.date +
                          " Phase " + phase + " Session " + slot + " — schedule shifted");
            }
        }

        return changed;
    }

    /// <summary>
    /// If two consecutive days are both Missed Session N (same phase/slot), the later day was a
    /// Rest that the old replan turned into a Session. Rebuild from the earlier miss with Rest kept.
    /// </summary>
    static bool RepairMissedRestDays(ModuleClinicSchedule mod)
    {
        if (mod == null || mod.days == null || mod.days.Count < 2)
            return false;

        bool changed = false;
        int guard = 0;
        while (guard++ < 16)
        {
            ClinicDayPlan later = null;
            ClinicDayPlan earlier = null;

            for (int i = 0; i < mod.days.Count; i++)
            {
                ClinicDayPlan day = mod.days[i];
                if (day == null || !day.missed || day.type != (int)ClinicDayPlanType.Session || day.slot < 1)
                    continue;
                if (!ProgressionConfig.TryParseDay(day.date, out DateTime dayDt))
                    continue;

                string prevDate = dayDt.AddDays(-1).ToString("yyyy-MM-dd");
                ClinicDayPlan prev = ClinicScheduleUtil.FindDay(mod, prevDate);
                if (prev == null || !prev.missed)
                    continue;
                if (prev.type != (int)ClinicDayPlanType.Session)
                    continue;
                if (prev.phase != day.phase || prev.slot != day.slot)
                    continue;

                // Consecutive same-slot misses → later day should have been Rest.
                later = day;
                earlier = prev;
                break;
            }

            if (later == null || earlier == null)
                break;

            mod.days.Remove(later);
            ClinicScheduleUtil.ReplanAfterMiss(mod, earlier.date, earlier.phase, earlier.slot);
            ClinicScheduleUtil.RebuildLaterPhases(mod, earlier.phase);
            changed = true;
            Debug.Log("[ClinicSchedule] Repaired false Rest-miss " + mod.moduleId + " " + later.date +
                      " — kept Rest after miss " + earlier.date);
        }

        return changed;
    }

    static ClinicDayPlan FindEarliestUnprocessedMiss(string profileId, ModuleClinicSchedule mod, string today)
    {
        if (mod == null || mod.days == null)
            return null;

        HashSet<string> playDates = CollectModulePlayDates(profileId, mod.moduleId);
        ClinicDayPlan earliest = null;

        for (int i = 0; i < mod.days.Count; i++)
        {
            ClinicDayPlan day = mod.days[i];
            if (day == null || string.IsNullOrEmpty(day.date))
                continue;
            if (string.CompareOrdinal(day.date, today) >= 0)
                continue; // today / future — not missed yet
            if (day.type != (int)ClinicDayPlanType.Session)
                continue;
            if (day.missed)
                continue; // already recorded as miss history
            if (day.slot < 1)
                continue;
            if (playDates.Contains(day.date))
                continue; // played that calendar day

            int completed = CountCompletedSessionsInPhase(profileId, mod.moduleId, day.phase);
            if (completed >= day.slot)
                continue; // slot already credited (e.g. early play)

            if (earliest == null || string.CompareOrdinal(day.date, earliest.date) < 0)
                earliest = day;
        }

        return earliest;
    }

    /// <summary>
    /// If progress already has play dates but schedule wasn't replanned (legacy), rebuild each module plot.
    /// </summary>
    static bool ReconcileFromProgress(ClinicScheduleState state)
    {
        if (state == null || string.IsNullOrEmpty(state.profileId) || state.modules == null)
            return false;

        bool changed = false;
        for (int i = 0; i < state.modules.Count; i++)
        {
            ModuleClinicSchedule mod = state.modules[i];
            if (mod == null || string.IsNullOrEmpty(mod.moduleId))
                continue;

            ModuleProgress progress = ProgressionService.GetModule(state.profileId, mod.moduleId);
            if (progress == null || progress.phaseWeeks == null)
                continue;

            for (int w = 0; w < progress.phaseWeeks.Count; w++)
            {
                PhaseWeekProgress week = progress.phaseWeeks[w];
                if (week == null || week.playDates == null || week.playDates.Count == 0)
                    continue;

                if (!ModuleScheduleNeedsReconcile(mod, week))
                    continue;

                List<string> dates = new List<string>(week.playDates);
                dates.Sort(StringComparer.Ordinal);
                for (int d = 0; d < dates.Count; d++)
                    ClinicScheduleUtil.ReplanAfterPlay(mod, dates[d], week.phase, d + 1);
                ClinicScheduleUtil.RebuildLaterPhases(mod, week.phase);
                changed = true;
            }
        }

        return changed;
    }

    static bool ModuleScheduleNeedsReconcile(ModuleClinicSchedule mod, PhaseWeekProgress week)
    {
        if (mod == null || week == null || week.playDates == null)
            return false;

        // Each completed slot must have a credited Session day (may be later than early play-on-rest).
        for (int i = 0; i < week.playDates.Count; i++)
        {
            int slot = i + 1;
            bool found = false;
            if (mod.days != null)
            {
                for (int d = 0; d < mod.days.Count; d++)
                {
                    ClinicDayPlan plan = mod.days[d];
                    if (plan == null || plan.phase != week.phase)
                        continue;
                    if (plan.type == (int)ClinicDayPlanType.Session && plan.slot == slot)
                    {
                        found = true;
                        break;
                    }
                }
            }

            if (!found)
                return true;
        }

        return false;
    }

    static void MigrateToPerModuleIfNeeded(ClinicScheduleState state)
    {
        if (state == null)
            return;

        if (state.modules == null)
            state.modules = new List<ModuleClinicSchedule>();

        if (state.schemaVersion >= ClinicScheduleState.CurrentSchema && state.modules.Count > 0)
            return;

        string start = !string.IsNullOrEmpty(state.trainingStartDate)
            ? state.trainingStartDate
            : ProgressionConfig.TodayManila();

        // Legacy shared days → copy template into each module (then they diverge on play).
        for (int i = 0; i < ProgressionConfig.AllModules.Length; i++)
        {
            string moduleId = ProgressionConfig.AllModules[i];
            if (ClinicScheduleUtil.FindModule(state, moduleId) != null)
                continue;

            var mod = new ModuleClinicSchedule
            {
                moduleId = moduleId,
                trainingStartDate = start,
                days = new List<ClinicDayPlan>()
            };

            if (state.days != null && state.days.Count > 0)
            {
                for (int d = 0; d < state.days.Count; d++)
                {
                    ClinicDayPlan src = state.days[d];
                    if (src == null) continue;
                    mod.days.Add(new ClinicDayPlan
                    {
                        date = src.date,
                        type = src.type,
                        slot = src.slot,
                        phase = src.phase,
                        moduleId = moduleId
                    });
                }

                EnsurePhasesThroughFour(mod, start);
            }
            else
            {
                mod.days = ClinicScheduleUtil.BuildFullProgram(start, moduleId);
            }

            state.modules.Add(mod);
        }

        state.schemaVersion = ClinicScheduleState.CurrentSchema;
        state.days = new List<ClinicDayPlan>(); // legacy cleared
        Save(state);
        Debug.Log("[ClinicSchedule] Migrated profile " + state.profileId + " to per-module schema v3 (Phases 1–4)");
    }

    /// <returns>True if anything was created/changed.</returns>
    static bool EnsureAllModuleSchedules(ClinicScheduleState state)
    {
        if (state == null)
            return false;

        if (state.modules == null)
            state.modules = new List<ModuleClinicSchedule>();

        bool changed = false;
        string start = !string.IsNullOrEmpty(state.trainingStartDate)
            ? state.trainingStartDate
            : ProgressionConfig.TodayManila();
        if (string.IsNullOrEmpty(state.trainingStartDate))
        {
            state.trainingStartDate = start;
            changed = true;
        }

        for (int i = 0; i < ProgressionConfig.AllModules.Length; i++)
        {
            string moduleId = ProgressionConfig.AllModules[i];
            ModuleClinicSchedule mod = ClinicScheduleUtil.FindModule(state, moduleId);
            if (mod == null)
            {
                mod = new ModuleClinicSchedule
                {
                    moduleId = moduleId,
                    trainingStartDate = start,
                    days = ClinicScheduleUtil.BuildFullProgram(start, moduleId)
                };
                state.modules.Add(mod);
                changed = true;
                continue;
            }

            if (mod.days == null || mod.days.Count == 0)
            {
                mod.trainingStartDate = start;
                mod.days = ClinicScheduleUtil.BuildFullProgram(start, moduleId);
                changed = true;
                continue;
            }

            if (EnsurePhasesThroughFour(mod, start))
                changed = true;
        }

        return changed;
    }

    /// <summary>Backfill missing Phase 2–4 weeks after the last plotted day.</summary>
    static bool EnsurePhasesThroughFour(ModuleClinicSchedule mod, string fallbackStart)
    {
        if (mod == null)
            return false;

        if (mod.days == null)
            mod.days = new List<ClinicDayPlan>();

        bool changed = false;
        for (int phase = 1; phase <= ProgressionConfig.PhaseCount; phase++)
        {
            if (ClinicScheduleUtil.HasPhasePlotted(mod, phase))
                continue;

            string weekStart = phase == 1 && mod.days.Count == 0
                ? (!string.IsNullOrEmpty(mod.trainingStartDate) ? mod.trainingStartDate : fallbackStart)
                : ClinicScheduleUtil.NextDayAfterLast(mod, fallbackStart);

            mod.days.AddRange(ClinicScheduleUtil.BuildPhaseWeek(weekStart, phase, mod.moduleId));
            changed = true;
        }

        if (changed)
        {
            mod.days.Sort((a, b) => string.CompareOrdinal(
                a != null ? a.date : string.Empty,
                b != null ? b.date : string.Empty));
        }

        return changed;
    }

    /// <summary>
    /// Wipe and reseed Phases 1–4 from startDate, then reconcile from progression playDates (SuperAdmin clear).
    /// </summary>
    public static ClinicScheduleState ResetAndSeedFullProgram(string profileId, string startDate)
    {
        if (string.IsNullOrEmpty(profileId))
            return null;

        if (string.IsNullOrEmpty(startDate))
            startDate = ProgressionConfig.TodayManila();

        var state = new ClinicScheduleState
        {
            profileId = profileId,
            trainingStartDate = startDate,
            schemaVersion = ClinicScheduleState.CurrentSchema,
            days = new List<ClinicDayPlan>(),
            modules = new List<ModuleClinicSchedule>()
        };

        for (int i = 0; i < ProgressionConfig.AllModules.Length; i++)
        {
            string moduleId = ProgressionConfig.AllModules[i];
            state.modules.Add(new ModuleClinicSchedule
            {
                moduleId = moduleId,
                trainingStartDate = startDate,
                days = ClinicScheduleUtil.BuildFullProgram(startDate, moduleId)
            });
        }

        ReconcileFromProgress(state);
        Save(state);
        FirebaseProfileSync.PushClinicSchedule(state);
        Debug.Log("[ClinicSchedule] Reset full program from " + startDate + " for " + profileId);
        return state;
    }

    public static ModuleClinicSchedule GetModuleSchedule(string profileId, string moduleId)
    {
        ClinicScheduleState state = GetCachedState(profileId);
        return ClinicScheduleUtil.FindModule(state, moduleId);
    }

    public static ClinicDayPlan GetModuleDayPlan(string profileId, string moduleId, string date)
    {
        ModuleClinicSchedule mod = GetModuleSchedule(profileId, moduleId);
        return ClinicScheduleUtil.FindDay(mod, date);
    }

    /// <summary>When a phase unlocks for a module, append next week plot after last planned day.</summary>
    public static void AppendPhaseWeekIfNeeded(string profileId, string moduleId, int phase)
    {
        ClinicScheduleState state = EnsureSchedule(profileId);
        ModuleClinicSchedule mod = ClinicScheduleUtil.FindModule(state, moduleId);
        if (mod == null)
            return;

        phase = ProgressionConfig.ClampPhase(phase);
        for (int i = 0; i < mod.days.Count; i++)
        {
            if (mod.days[i] != null && mod.days[i].phase == phase)
                return;
        }

        string start = ProgressionConfig.TodayManila();
        if (ProgressionConfig.TryParseDay(start, out DateTime today))
        {
            DateTime nextStart = today;
            for (int i = 0; i < mod.days.Count; i++)
            {
                if (mod.days[i] == null) continue;
                if (ProgressionConfig.TryParseDay(mod.days[i].date, out DateTime d) && d >= nextStart)
                    nextStart = d.AddDays(1);
            }

            start = nextStart.ToString("yyyy-MM-dd");
        }

        mod.days.AddRange(ClinicScheduleUtil.BuildPhaseWeek(start, phase, moduleId));
        Save(state);
        FirebaseProfileSync.PushClinicSchedule(state);
    }

    /// <summary>Legacy overload — append for every module that just unlocked this phase.</summary>
    public static void AppendPhaseWeekIfNeeded(string profileId, int phase)
    {
        for (int i = 0; i < ProgressionConfig.AllModules.Length; i++)
            AppendPhaseWeekIfNeeded(profileId, ProgressionConfig.AllModules[i], phase);
    }

    public static HashSet<string> CollectAllPlayDates(string profileId)
    {
        if (string.IsNullOrEmpty(profileId))
            return new HashSet<string>(StringComparer.Ordinal);

        if (memPlayDates != null && string.Equals(memProfileId, profileId, StringComparison.Ordinal))
            return memPlayDates;

        if (string.Equals(memProfileId, profileId, StringComparison.Ordinal) || memState == null)
            RebuildPlayDateCaches(profileId);

        if (memPlayDates != null && string.Equals(memProfileId, profileId, StringComparison.Ordinal))
            return memPlayDates;

        return BuildAllPlayDates(profileId);
    }

    static HashSet<string> BuildAllPlayDates(string profileId)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        ProfileProgressState progress = ProgressionService.Load(profileId);
        if (progress == null || progress.modules == null)
            return set;

        for (int m = 0; m < progress.modules.Count; m++)
        {
            ModuleProgress module = progress.modules[m];
            if (module == null || module.phaseWeeks == null)
                continue;

            for (int w = 0; w < module.phaseWeeks.Count; w++)
            {
                PhaseWeekProgress week = module.phaseWeeks[w];
                if (week == null || week.playDates == null)
                    continue;

                for (int d = 0; d < week.playDates.Count; d++)
                {
                    if (!string.IsNullOrEmpty(week.playDates[d]))
                        set.Add(week.playDates[d]);
                }
            }
        }

        return set;
    }

    public static HashSet<string> CollectModulePlayDates(string profileId, string moduleId)
    {
        if (string.IsNullOrEmpty(profileId) || string.IsNullOrEmpty(moduleId))
            return new HashSet<string>(StringComparer.Ordinal);

        if (memModulePlayDates != null &&
            string.Equals(memProfileId, profileId, StringComparison.Ordinal) &&
            memModulePlayDates.TryGetValue(moduleId, out HashSet<string> cached))
            return cached;

        return BuildModulePlayDates(profileId, moduleId);
    }

    static HashSet<string> BuildModulePlayDates(string profileId, string moduleId)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        ModuleProgress module = ProgressionService.GetModule(profileId, moduleId);
        if (module == null || module.phaseWeeks == null)
            return set;

        for (int w = 0; w < module.phaseWeeks.Count; w++)
        {
            PhaseWeekProgress week = module.phaseWeeks[w];
            if (week == null || week.playDates == null)
                continue;
            for (int d = 0; d < week.playDates.Count; d++)
            {
                if (!string.IsNullOrEmpty(week.playDates[d]))
                    set.Add(week.playDates[d]);
            }
        }

        return set;
    }

    public static bool IsCacheWarm(string profileId)
    {
        return !string.IsNullOrEmpty(profileId) &&
               memState != null &&
               string.Equals(memProfileId, profileId, StringComparison.Ordinal);
    }

    /// <summary>Precompute marks for one month — Next/Prev month paints from this map.</summary>
    public static Dictionary<string, ClinicDayMark> GetOrBuildMonthMarks(string profileId, int year, int month)
    {
        string key = (profileId ?? "") + ":" + year + "-" + month.ToString("00");
        if (memMonthMarks != null && string.Equals(memMonthKey, key, StringComparison.Ordinal))
            return memMonthMarks;

        var dict = new Dictionary<string, ClinicDayMark>(StringComparer.Ordinal);
        if (string.IsNullOrEmpty(profileId))
        {
            memMonthKey = key;
            memMonthMarks = dict;
            return dict;
        }

        EnsurePlayDateCaches(profileId);

        HashSet<string> playDates = CollectAllPlayDates(profileId);
        int daysInMonth = DateTime.DaysInMonth(year, month);
        for (int day = 1; day <= daysInMonth; day++)
        {
            string date = new DateTime(year, month, day).ToString("yyyy-MM-dd");
            dict[date] = GetMark(profileId, date, playDates);
        }

        memMonthKey = key;
        memMonthMarks = dict;
        return dict;
    }

    /// <summary>Aggregate mark for month cell (any module).</summary>
    public static ClinicDayMark GetMark(string profileId, string date, HashSet<string> playDates = null)
    {
        playDates = playDates ?? CollectAllPlayDates(profileId);
        bool played = playDates.Contains(date);
        string today = ProgressionConfig.TodayManila();
        bool isPast = string.CompareOrdinal(date, today) < 0;
        bool isToday = date == today;

        ClinicScheduleState state = GetCachedState(profileId);
        bool anySession = false;
        bool anyRest = false;
        bool anyEarlyPlay = false;

        bool anyMissed = false;
        bool anyCompletedSlot = false;

        if (state != null && state.modules != null)
        {
            for (int i = 0; i < state.modules.Count; i++)
            {
                ModuleClinicSchedule mod = state.modules[i];
                ClinicDayPlan plan = ClinicScheduleUtil.FindDay(mod, date);
                HashSet<string> modPlays = CollectModulePlayDates(profileId, mod != null ? mod.moduleId : null);
                bool modPlayed = modPlays != null && modPlays.Contains(date);

                if (plan == null)
                {
                    if (modPlayed) anyEarlyPlay = true;
                    continue;
                }

                // Rest days are never misses — soft rest with no play is still just Rest.
                if (plan.type == (int)ClinicDayPlanType.Rest)
                {
                    anyRest = true;
                    if (modPlayed)
                        anyEarlyPlay = true;
                    continue;
                }

                if (plan.missed)
                {
                    anyMissed = true;
                    continue;
                }

                bool plannedSession = plan.type == (int)ClinicDayPlanType.Session;
                if (modPlayed && !plannedSession)
                    anyEarlyPlay = true;
                if (plannedSession)
                {
                    anySession = true;
                    int completed = CountCompletedSessionsInPhase(profileId, mod.moduleId, plan.phase);
                    if (plan.slot > 0 && completed >= plan.slot)
                        anyCompletedSlot = true;
                }
            }
        }

        if (anyMissed && !played && !anyCompletedSlot)
            return ClinicDayMark.Missed;

        if (played)
            return anyEarlyPlay ? ClinicDayMark.CompletedEarly : ClinicDayMark.CompletedOnPlan;

        if (anyCompletedSlot)
            return ClinicDayMark.CompletedOnPlan;

        // Past unplayed Session only — Rest days never become Missed.
        if (anySession && isPast)
            return ClinicDayMark.Missed;

        if (anySession)
            return ClinicDayMark.PlannedSession;

        if (anyRest)
            return ClinicDayMark.PlannedRest;

        return isToday ? ClinicDayMark.Today : ClinicDayMark.None;
    }

    public static ClinicDayMark GetModuleMark(string profileId, string moduleId, string date)
    {
        ClinicDayPlan plan = GetModuleDayPlan(profileId, moduleId, date);
        HashSet<string> playDates = CollectModulePlayDates(profileId, moduleId);
        bool played = playDates.Contains(date);
        string today = ProgressionConfig.TodayManila();
        bool isPast = string.CompareOrdinal(date, today) < 0;
        bool isToday = date == today;

        if (plan == null)
        {
            if (played) return ClinicDayMark.CompletedEarly;
            return isToday ? ClinicDayMark.Today : ClinicDayMark.None;
        }

        // Rest day is never Missed (even if a bad missed flag was stored).
        if (plan.type == (int)ClinicDayPlanType.Rest)
        {
            if (played) return ClinicDayMark.CompletedEarly;
            return ClinicDayMark.PlannedRest;
        }

        if (plan.missed)
            return ClinicDayMark.Missed;

        bool plannedSession = plan.type == (int)ClinicDayPlanType.Session;
        if (played)
            return plannedSession ? ClinicDayMark.CompletedOnPlan : ClinicDayMark.CompletedEarly;

        if (plannedSession)
        {
            int completed = CountCompletedSessionsInPhase(profileId, moduleId, plan.phase);
            if (plan.slot > 0 && completed >= plan.slot)
                return ClinicDayMark.CompletedOnPlan;
            if (isPast)
                return ClinicDayMark.Missed;
            return ClinicDayMark.PlannedSession;
        }

        return ClinicDayMark.PlannedRest;
    }

    /// <summary>True if playing today would create a 5th consecutive play day (clinic-wide).</summary>
    public static bool WouldCreateFiveConsecutivePlayDays(string profileId, string today)
    {
        HashSet<string> playDates = CollectAllPlayDates(profileId);
        if (playDates.Contains(today))
            return false;

        if (!ProgressionConfig.TryParseDay(today, out DateTime day))
            return false;

        int streakBefore = 0;
        DateTime cursor = day.AddDays(-1);
        for (int i = 0; i < 8; i++)
        {
            string key = cursor.ToString("yyyy-MM-dd");
            if (!playDates.Contains(key))
                break;
            streakBefore++;
            cursor = cursor.AddDays(-1);
        }

        return streakBefore >= 4;
    }

    public static void OnSimulationRecorded(string profileId, string moduleId, string playedOn, int phase)
    {
        if (string.IsNullOrEmpty(profileId) || string.IsNullOrEmpty(moduleId) || string.IsNullOrEmpty(playedOn))
            return;

        ClinicScheduleState state = EnsureSchedule(profileId, pushToCloud: false);
        ModuleClinicSchedule mod = ClinicScheduleUtil.FindModule(state, moduleId);
        if (mod == null)
            return;

        phase = ProgressionConfig.ClampPhase(phase);
        int completedSlot = CountCompletedSessionsInPhase(profileId, moduleId, phase);
        if (completedSlot < 1)
            completedSlot = 1;

        ClinicScheduleUtil.ReplanAfterPlay(mod, playedOn, phase, completedSlot);
        ClinicScheduleUtil.RebuildLaterPhases(mod, phase);
        Save(state);
        RebuildPlayDateCaches(profileId);
        FirebaseProfileSync.PushClinicSchedule(state);
        Debug.Log("[ClinicSchedule] Replanned " + moduleId + " after play " + playedOn +
                  " phase " + phase + " session " + completedSlot);
    }

    /// <summary>Legacy signature — prefer module-aware overload.</summary>
    public static void OnSimulationRecorded(string profileId, string playedOn)
    {
        OnSimulationRecorded(profileId, ProgressionConfig.ReactionLight, playedOn, 1);
    }

    static int CountCompletedSessionsInPhase(string profileId, string moduleId, int phase)
    {
        ModuleProgress module = ProgressionService.GetModule(profileId, moduleId);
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

        return Math.Min(count, ProgressionConfig.MaxPlayDaysPerWeek);
    }
}
