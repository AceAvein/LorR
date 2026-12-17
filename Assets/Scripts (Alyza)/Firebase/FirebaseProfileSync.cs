using System;
using System.Collections.Generic;
using Firebase.Extensions;
using Firebase.Firestore;
using UnityEngine;

/// <summary>
/// Bidirectional profile sync with Firestore.
/// Push: game create/update/delete → cloud.
/// Pull: cloud (incl. Console edits) → game via listener + server poll. Firebase wins.
/// </summary>
public static class FirebaseProfileSync
{
    const string UsersCollection = "users";
    const string DevicesCollection = "devices";
    const string ModulesCollection = "modules";
    const string KnownRemoteIdsKey = "Firebase.KnownUserIds";

    static ListenerRegistration usersListener;
    static bool initialSnapshotHandled;
    static bool pullInFlight;
    static bool permissionDeniedLogged;
    static HashSet<string> lastQueryIds = new HashSet<string>(StringComparer.Ordinal);
    /// <summary>profileId → last cloud updatedAt stamp we already pulled progress for.</summary>
    static readonly Dictionary<string, string> progressPulledStamp =
        new Dictionary<string, string>(StringComparer.Ordinal);
    static readonly HashSet<string> progressPullInFlight = new HashSet<string>(StringComparer.Ordinal);
    static readonly Queue<string> progressPullQueue = new Queue<string>();
    static readonly HashSet<string> progressQueued = new HashSet<string>(StringComparer.Ordinal);
    static bool progressQueueRunning;

    /// <summary>True after the first successful cloud users pull for this device.</summary>
    public static bool InitialCloudPullComplete { get; private set; }

    /// <summary>Fired once the first Firebase profile pull finishes (or fails open for offline).</summary>
    public static event Action OnInitialCloudPullComplete;

    static FirebaseFirestore Db
    {
        get
        {
            try { return FirebaseFirestore.DefaultInstance; }
            catch (Exception ex)
            {
                Debug.LogWarning("[Firebase] Firestore unavailable: " + ex.Message);
                return null;
            }
        }
    }

    /// <summary>All clinic users (shared across every headset). Not filtered by deviceId.</summary>
    static Query AllUsersQuery
    {
        get
        {
            var db = Db;
            if (db == null || string.IsNullOrEmpty(FirebaseBootstrap.DeviceId))
                return null;

            return db.Collection(UsersCollection);
        }
    }

    public static void StartSyncFromCloud()
    {
        if (!CanWrite() || AllUsersQuery == null)
        {
            Debug.LogWarning("[Firebase] StartSyncFromCloud skipped (not ready). Continuing with local profiles.");
            MarkInitialCloudPullComplete(0);
            return;
        }

        StopSync();
        initialSnapshotHandled = false;
        InitialCloudPullComplete = false;
        lastQueryIds = new HashSet<string>(StringComparer.Ordinal);

        Query query = AllUsersQuery;

        try
        {
            usersListener = query.Listen(snapshot =>
            {
                FirebaseBootstrap.RunOnMainThread(() => ApplyQuerySnapshot(snapshot, fromListen: true));
            });
        }
        catch (Exception ex)
        {
            Debug.LogWarning("[Firebase] Listen failed to start: " + ex.Message);
        }

        // Immediate server pull + short poll so Console edits always land even if Listen is flaky.
        PullOnceFromServer();
        FirebaseBootstrap.StartProfilePoll();

        Debug.Log("[Firebase] Listening + polling ALL users (shared clinic DB). authUid=" + FirebaseBootstrap.DeviceId);
    }

    public static void StopSync()
    {
        FirebaseBootstrap.StopProfilePoll();

        if (usersListener != null)
        {
            usersListener.Stop();
            usersListener = null;
        }

        initialSnapshotHandled = false;
        InitialCloudPullComplete = false;
        pullInFlight = false;
    }

    /// <summary>True when this profile id was seen on Firebase (or successfully upserted).</summary>
    public static bool IsKnownOnCloud(string profileId)
    {
        if (string.IsNullOrEmpty(profileId))
            return false;
        if (lastQueryIds.Contains(profileId))
            return true;
        return LoadKnownRemoteIds().Contains(profileId);
    }

    /// <summary>
    /// If a local profile is not on Firebase yet, create/update the cloud user doc.
    /// Call when the player selects that account.
    /// </summary>
    public static void UpsertLocalIfMissing(UserProfile profile)
    {
        if (profile == null || string.IsNullOrEmpty(profile.id))
            return;
        if (IsKnownOnCloud(profile.id))
            return;

        UpsertProfile(profile, isNew: true);
    }

    /// <summary>Force a server read (bypasses local cache when possible).</summary>
    public static void PullOnceFromServer()
    {
        if (!CanWrite() || pullInFlight)
            return;

        Query query = AllUsersQuery;
        if (query == null)
            return;

        pullInFlight = true;

        query.GetSnapshotAsync(Source.Server)
            .ContinueWithOnMainThread(task =>
            {
                pullInFlight = false;

                if (task.IsFaulted || task.IsCanceled)
                {
                    HandlePullPermissionOrError(task.Exception);
                    // Do not block builds/profile select forever if cloud is unreachable.
                    if (!initialSnapshotHandled)
                        MarkInitialCloudPullComplete(0);
                    return;
                }

                permissionDeniedLogged = false;
                if (task.Result != null)
                    ApplyQuerySnapshot(task.Result, fromListen: false);
                else if (!initialSnapshotHandled)
                    MarkInitialCloudPullComplete(0);
            });
    }

    static void HandlePullPermissionOrError(Exception exception)
    {
        string message = exception != null ? exception.ToString() : string.Empty;
        bool denied = message.IndexOf("insufficient permissions", StringComparison.OrdinalIgnoreCase) >= 0
                      || message.IndexOf("PermissionDenied", StringComparison.OrdinalIgnoreCase) >= 0;

        if (denied)
        {
            FirebaseBootstrap.StopProfilePoll();
            if (!permissionDeniedLogged)
            {
                permissionDeniedLogged = true;
                Debug.LogWarning(
                    "[Firebase] Firestore READ blocked by Security Rules. " +
                    "In Firebase Console → Firestore → Rules, paste firestore.test.rules (or firestore.rules) and click Publish. " +
                    "Writes can work while queries/pulls still fail if read is denied.");
            }

            if (!initialSnapshotHandled)
                MarkInitialCloudPullComplete(0);
            return;
        }

        Debug.LogWarning("[Firebase] Pull failed: " + exception);
    }

    static void ApplyQuerySnapshot(QuerySnapshot snapshot, bool fromListen)
    {
        if (ProfileManager.Instance == null || snapshot == null)
            return;

        var remoteIds = new HashSet<string>(StringComparer.Ordinal);
        int applied = 0;

        foreach (DocumentSnapshot doc in snapshot.Documents)
        {
            UserProfile remote = FromDocument(doc);
            if (remote == null || string.IsNullOrEmpty(remote.id))
                continue;

            remoteIds.Add(remote.id);
            if (ProfileManager.Instance.ApplyRemoteUpsert(remote))
            {
                applied++;
                Debug.Log("[Firebase] Remote profile applied: " + remote.id + " → " + remote.name);
            }

            RememberKnownRemoteId(remote.id);

            // Hydrate progress only when missing/stale — never on every 1.5s poll (Quest lag).
            string stamp = GetUpdatedAtStamp(doc);
            if (NeedsProgressPull(remote.id, stamp))
                EnqueueProgressPull(remote.id, stamp, prioritize: IsCurrentProfile(remote.id));
        }

        if (!initialSnapshotHandled)
        {
            initialSnapshotHandled = true;
            HandleInitialCloudDeletes(remoteIds);
            lastQueryIds = remoteIds;
            SaveKnownRemoteIds(remoteIds);
            PullDeviceCurrentProfile();
            MarkInitialCloudPullComplete(remoteIds.Count);
        }
        else
        {
            // Docs removed from the shared users collection were deleted in Console.
            foreach (string previousId in lastQueryIds)
            {
                if (remoteIds.Contains(previousId))
                    continue;

                ProfileManager.Instance.ApplyRemoteDelete(previousId);
                ForgetKnownRemoteId(previousId);
                Debug.Log("[Firebase] Remote profile removed: " + previousId);
            }

            lastQueryIds = remoteIds;
            SaveKnownRemoteIds(remoteIds);
        }

        if (applied > 0 && fromListen)
            Debug.Log("[Firebase] Listen snapshot applied changes=" + applied);
    }

    static void MarkInitialCloudPullComplete(int remoteCount)
    {
        if (InitialCloudPullComplete)
            return;

        InitialCloudPullComplete = true;
        Debug.Log("[Firebase] Initial cloud sync done. remoteCount=" + remoteCount);
        OnInitialCloudPullComplete?.Invoke();
    }

    /// <summary>
    /// On first pull: remove locals that used to exist on cloud but were deleted remotely.
    /// Keep never-uploaded local profiles until the user selects them (then upsert).
    /// </summary>
    static void HandleInitialCloudDeletes(HashSet<string> remoteIds)
    {
        HashSet<string> previouslyKnown = LoadKnownRemoteIds();
        List<UserProfile> locals = new List<UserProfile>(ProfileManager.Instance.Profiles);

        for (int i = 0; i < locals.Count; i++)
        {
            UserProfile local = locals[i];
            if (local == null || string.IsNullOrEmpty(local.id))
                continue;
            if (remoteIds.Contains(local.id))
                continue;

            if (previouslyKnown.Contains(local.id))
            {
                ProfileManager.Instance.ApplyRemoteDelete(local.id);
                ForgetKnownRemoteId(local.id);
                Debug.Log("[Firebase] Removed local profile deleted on cloud: " + local.id);
            }
        }
    }

    static void PullDeviceCurrentProfile()
    {
        var db = Db;
        if (db == null || ProfileManager.Instance == null)
            return;

        db.Collection(DevicesCollection).Document(FirebaseBootstrap.DeviceId)
            .GetSnapshotAsync(Source.Server)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.Result == null || !task.Result.Exists)
                    return;

                string currentId = GetString(task.Result, "currentProfileId", string.Empty);
                if (string.IsNullOrEmpty(currentId))
                    return;

                UserProfile profile = ProfileManager.Instance.FindProfileById(currentId);
                if (profile != null)
                    ProfileManager.Instance.SelectProfile(profile, syncRemote: false);
            });
    }

    public static UserProfile FromDocument(DocumentSnapshot doc)
    {
        if (doc == null || !doc.Exists)
            return null;

        // Prefer displayName; accept "name" if Console/manual docs use that key.
        string rawName = GetString(doc, "displayName", string.Empty);
        if (string.IsNullOrEmpty(rawName))
            rawName = GetString(doc, "name", string.Empty);

        string name = ProfileManager.SanitizeName(rawName);
        if (string.IsNullOrEmpty(name))
            return null;

        string email = ProfileManager.NormalizeEmail(GetString(doc, "email", string.Empty));
        bool notifyEmail = GetBool(doc, "notifyEmail", !string.IsNullOrEmpty(email));
        return new UserProfile
        {
            id = doc.Id,
            name = name,
            imagePath = GetString(doc, "imagePath", string.Empty),
            avatarIndex = Mathf.Max(0, GetInt(doc, "avatarIndex", 0)),
            nonDominantIsLeft = GetBool(doc, "nonDominantIsLeft", true),
            email = email,
            notifyEmail = notifyEmail && !string.IsNullOrEmpty(email)
        };
    }

    public static void UpsertProfile(UserProfile profile, bool isNew = false)
    {
        if (!CanWrite() || profile == null || string.IsNullOrEmpty(profile.id))
        {
            // Queue cloud seed for when Auth is ready; user doc must exist first.
            if (profile != null && !string.IsNullOrEmpty(profile.id))
                ProgressionService.SeedProfile(profile.id, pushToCloud: true);
            return;
        }

        var db = Db;
        if (db == null)
            return;

        string email = ProfileManager.NormalizeEmail(profile.email);
        bool notifyEmail = profile.notifyEmail && !string.IsNullOrEmpty(email);
        var data = new Dictionary<string, object>
        {
            { "displayName", profile.name ?? string.Empty },
            { "nonDominantIsLeft", profile.nonDominantIsLeft },
            { "avatarIndex", profile.avatarIndex },
            { "imagePath", profile.imagePath ?? string.Empty },
            { "email", email },
            { "notifyEmail", notifyEmail },
            { "timezone", "Asia/Manila" },
            { "lastDeviceId", FirebaseBootstrap.DeviceId ?? string.Empty },
            { "updatedAt", FieldValue.ServerTimestamp }
        };

        // Keep original creator deviceId; do not overwrite when another headset updates the shared user.
        if (isNew)
        {
            data["deviceId"] = FirebaseBootstrap.DeviceId ?? string.Empty;
            data["createdAt"] = FieldValue.ServerTimestamp;
        }

        string profileId = profile.id;
        db.Collection(UsersCollection).Document(profileId)
            .SetAsync(data, SetOptions.MergeAll)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                {
                    Debug.LogWarning("[Firebase] Profile upsert failed: " + task.Exception);
                    return;
                }

                RememberKnownRemoteId(profileId);
                // Modules rules require the parent user doc to exist — seed only after upsert succeeds.
                ProgressionService.SeedModulesAfterUserDocExists(profileId);
                ClinicScheduleService.EnsureSchedule(profileId);
            });
    }

    public static void PushClinicSchedule(ClinicScheduleState state)
    {
        if (!CanWrite() || state == null || string.IsNullOrEmpty(state.profileId))
            return;

        var db = Db;
        if (db == null)
            return;

        DocumentReference userRef = db.Collection(UsersCollection).Document(state.profileId);
        userRef.SetAsync(new Dictionary<string, object>
        {
            { "trainingStartDate", state.trainingStartDate ?? string.Empty },
            { "clinicScheduleSchema", ClinicScheduleState.CurrentSchema },
            { "updatedAt", FieldValue.ServerTimestamp }
        }, SetOptions.MergeAll);

        WriteBatch batch = db.StartBatch();
        int ops = 0;
        int dayCount = 0;

        void WriteDay(ClinicDayPlan day)
        {
            if (day == null || string.IsNullOrEmpty(day.date))
                return;

            string moduleId = string.IsNullOrEmpty(day.moduleId) ? "_" : day.moduleId;
            string docId = moduleId + "__" + day.date;
            DocumentReference dayRef = userRef.Collection("clinicSchedule").Document(docId);
            batch.Set(dayRef, new Dictionary<string, object>
            {
                { "date", day.date },
                { "moduleId", moduleId },
                { "type", day.type == (int)ClinicDayPlanType.Session ? "session" : "rest" },
                { "slot", day.slot },
                { "phase", day.phase },
                { "updatedAt", FieldValue.ServerTimestamp }
            }, SetOptions.MergeAll);
            ops++;
            dayCount++;

            if (ops >= 400)
            {
                batch.CommitAsync();
                batch = db.StartBatch();
                ops = 0;
            }
        }

        if (state.modules != null)
        {
            for (int m = 0; m < state.modules.Count; m++)
            {
                ModuleClinicSchedule mod = state.modules[m];
                if (mod == null || mod.days == null)
                    continue;
                for (int i = 0; i < mod.days.Count; i++)
                    WriteDay(mod.days[i]);
            }
        }
        else if (state.days != null)
        {
            for (int i = 0; i < state.days.Count; i++)
                WriteDay(state.days[i]);
        }

        if (ops > 0)
        {
            batch.CommitAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                    Debug.LogWarning("[Firebase] Clinic schedule push failed: " + task.Exception);
                else
                    Debug.Log("[Firebase] Clinic schedule synced (" + dayCount + " module-days)");
            });
        }
    }

    public static void DeleteProfile(string profileId)
    {
        if (!CanWrite() || string.IsNullOrEmpty(profileId))
            return;

        var db = Db;
        if (db == null)
            return;

        ForgetKnownRemoteId(profileId);

        db.Collection(UsersCollection).Document(profileId)
            .DeleteAsync()
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                    Debug.LogWarning("[Firebase] Profile delete failed: " + task.Exception);
            });
    }

    public static void SetCurrentProfile(string profileId)
    {
        if (!CanWrite())
            return;

        var db = Db;
        if (db == null)
            return;

        var data = new Dictionary<string, object>
        {
            { "currentProfileId", profileId ?? string.Empty },
            { "updatedAt", FieldValue.ServerTimestamp }
        };

        db.Collection(DevicesCollection).Document(FirebaseBootstrap.DeviceId)
            .SetAsync(data, SetOptions.MergeAll)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                    Debug.LogWarning("[Firebase] Device current profile failed: " + task.Exception);
            });
    }

    /// <summary>
    /// Create modules/phases skeleton. Commits in one batch.
    /// onComplete(true) only after Firestore accepts the write.
    /// </summary>
    public static bool SeedModuleProgress(
        string profileId,
        ProfileProgressState state,
        Action<bool> onComplete = null)
    {
        if (!CanWrite() || string.IsNullOrEmpty(profileId) || state == null)
        {
            onComplete?.Invoke(false);
            return false;
        }

        var db = Db;
        if (db == null)
        {
            onComplete?.Invoke(false);
            return false;
        }

        ProgressionService.EnsureAllModules(state);

        WriteBatch batch = db.StartBatch();
        int ops = 0;

        for (int i = 0; i < state.modules.Count; i++)
        {
            ModuleProgress module = state.modules[i];
            if (module == null || string.IsNullOrEmpty(module.moduleId))
                continue;

            DocumentReference moduleRef = db.Collection(UsersCollection)
                .Document(profileId)
                .Collection(ModulesCollection)
                .Document(module.moduleId);

            batch.Set(moduleRef, new Dictionary<string, object>
            {
                { "moduleId", module.moduleId },
                { "unlockedThroughPhase", module.unlockedThroughPhase },
                { "currentPhase", module.currentPhase },
                { "currentWeekStart", module.currentWeekStart ?? string.Empty },
                { "playDatesThisWeek", module.playDatesThisWeek ?? new List<string>() },
                { "updatedAt", FieldValue.ServerTimestamp }
            }, SetOptions.MergeAll);
            ops++;

            for (int phase = 1; phase <= ProgressionConfig.PhaseCount; phase++)
            {
                DocumentReference phaseRef = moduleRef.Collection("phases").Document(phase.ToString());
                batch.Set(phaseRef, BuildEmptyPhaseFields(phase), SetOptions.MergeAll);
                ops++;

                // 4 visible session slots under days/ so Console shows structure before play.
                for (int slot = 1; slot <= ProgressionConfig.MaxPlayDaysPerWeek; slot++)
                {
                    DocumentReference dayRef = phaseRef.Collection("days").Document("sessionSlot" + slot);
                    batch.Set(dayRef, BuildEmptyDayFields(phase, slot), SetOptions.MergeAll);
                    ops++;
                }
            }
        }

        if (ops == 0)
        {
            onComplete?.Invoke(false);
            return false;
        }

        batch.CommitAsync().ContinueWithOnMainThread(task =>
        {
            if (task.IsFaulted)
            {
                Debug.LogWarning("[Firebase] Module seed FAILED for " + profileId + ": " + task.Exception);
                onComplete?.Invoke(false);
                return;
            }

            Debug.Log("[Firebase] Seeded module progression for " + profileId + " (" + ops + " writes)");
            onComplete?.Invoke(true);
        });

        return true;
    }

    /// <summary>
    /// Push complete module history (all phases + session slots with results) for SuperAdmin / restores.
    /// </summary>
    public static void PushFullProgressHistory(string profileId, ProfileProgressState state)
    {
        if (!CanWrite() || string.IsNullOrEmpty(profileId) || state == null || state.modules == null)
            return;

        var db = Db;
        if (db == null)
            return;

        WriteBatch batch = db.StartBatch();
        int ops = 0;
        int dayWrites = 0;

        void FlushIfNeeded()
        {
            if (ops < 400)
                return;
            batch.CommitAsync();
            batch = db.StartBatch();
            ops = 0;
        }

        for (int m = 0; m < state.modules.Count; m++)
        {
            ModuleProgress module = state.modules[m];
            if (module == null || string.IsNullOrEmpty(module.moduleId))
                continue;

            DocumentReference moduleRef = db.Collection(UsersCollection)
                .Document(profileId)
                .Collection(ModulesCollection)
                .Document(module.moduleId);

            batch.Set(moduleRef, new Dictionary<string, object>
            {
                { "moduleId", module.moduleId },
                { "unlockedThroughPhase", module.unlockedThroughPhase },
                { "currentPhase", module.currentPhase },
                { "currentWeekStart", module.currentWeekStart ?? string.Empty },
                { "playDatesThisWeek", module.playDatesThisWeek ?? new List<string>() },
                { "perfectClear", true },
                { "updatedAt", FieldValue.ServerTimestamp }
            }, SetOptions.MergeAll);
            ops++;
            FlushIfNeeded();

            for (int phase = 1; phase <= ProgressionConfig.PhaseCount; phase++)
            {
                PhaseWeekProgress week = null;
                if (module.phaseWeeks != null)
                {
                    for (int w = 0; w < module.phaseWeeks.Count; w++)
                    {
                        if (module.phaseWeeks[w] != null && module.phaseWeeks[w].phase == phase)
                            week = module.phaseWeeks[w];
                    }
                }

                DocumentReference phaseRef = moduleRef.Collection("phases").Document(phase.ToString());
                batch.Set(phaseRef, new Dictionary<string, object>
                {
                    { "phase", phase },
                    { "weekStart", week != null ? (week.weekStart ?? string.Empty) : string.Empty },
                    { "playDates", week != null && week.playDates != null ? week.playDates : new List<string>() },
                    { "weekEvaluated", week != null && week.weekEvaluated },
                    { "weekPassed", week != null && week.weekPassed },
                    { "averageUnguidedScore", week != null ? week.averageUnguidedScore : 0f },
                    { "sessionSlots", ProgressionConfig.MaxPlayDaysPerWeek },
                    { "updatedAt", FieldValue.ServerTimestamp }
                }, SetOptions.MergeAll);
                ops++;
                FlushIfNeeded();

                for (int slot = 1; slot <= ProgressionConfig.MaxPlayDaysPerWeek; slot++)
                {
                    DaySessionSave day = null;
                    if (week != null && week.days != null && slot - 1 < week.days.Count)
                        day = week.days[slot - 1];

                    DocumentReference dayRef = phaseRef.Collection("days").Document("sessionSlot" + slot);
                    if (day != null)
                    {
                        batch.Set(dayRef, new Dictionary<string, object>
                        {
                            { "placeholder", false },
                            { "sessionSlot", slot },
                            { "playedOn", day.playedOn ?? string.Empty },
                            { "phase", day.phase },
                            { "mode", day.mode ?? ProgressionConfig.ModeUnguided },
                            { "primaryScore", day.primaryScore },
                            { "passed", day.passed },
                            { "accuracy", day.accuracy },
                            { "completionTimeSec", day.completionTimeSec },
                            { "averageReactionMs", day.averageReactionMs },
                            { "avgDeviationMm", day.avgDeviationMm },
                            { "maxDeviationMm", day.maxDeviationMm },
                            { "interceptionRate", day.interceptionRate },
                            { "correct", day.correct },
                            { "incorrect", day.incorrect },
                            { "missed", day.missed },
                            { "success", day.success },
                            { "fail", day.fail },
                            { "patternsCompleted", day.patternsCompleted },
                            { "patternTotal", day.patternTotal },
                            { "metricsJson", day.metricsJson ?? "{}" },
                            { "savedAt", FieldValue.ServerTimestamp }
                        }, SetOptions.MergeAll);
                        dayWrites++;
                    }
                    else
                    {
                        batch.Set(dayRef, BuildEmptyDayFields(phase, slot), SetOptions.MergeAll);
                    }

                    ops++;
                    FlushIfNeeded();
                }
            }
        }

        if (ops > 0)
        {
            batch.CommitAsync().ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                    Debug.LogWarning("[Firebase] Full progress history push failed: " + task.Exception);
                else
                    Debug.Log("[Firebase] Full progress history pushed for " + profileId +
                              " (" + dayWrites + " session results)");
            });
        }
    }

    /// <summary>Push module meta + single day overwrite under phases/{phase}/days/{date}.</summary>
    public static void PushModuleProgress(string profileId, ModuleProgress module, DaySessionSave day)
    {
        if (!CanWrite() || string.IsNullOrEmpty(profileId) || module == null || day == null)
            return;

        var db = Db;
        if (db == null)
            return;

        WriteModuleDoc(db, profileId, module);

        PhaseWeekProgress active = null;
        if (module.phaseWeeks != null)
        {
            for (int i = module.phaseWeeks.Count - 1; i >= 0; i--)
            {
                PhaseWeekProgress week = module.phaseWeeks[i];
                if (week != null && week.phase == day.phase)
                {
                    active = week;
                    break;
                }
            }
        }

        DocumentReference phaseRef = db.Collection(UsersCollection)
            .Document(profileId)
            .Collection(ModulesCollection)
            .Document(module.moduleId)
            .Collection("phases")
            .Document(day.phase.ToString());

        phaseRef.SetAsync(new Dictionary<string, object>
        {
            { "phase", day.phase },
            { "weekStart", active != null ? (active.weekStart ?? string.Empty) : string.Empty },
            { "playDates", active != null && active.playDates != null ? active.playDates : new List<string>() },
            { "weekEvaluated", active != null && active.weekEvaluated },
            { "weekPassed", active != null && active.weekPassed },
            { "averageUnguidedScore", active != null ? active.averageUnguidedScore : 0f },
            { "sessionSlots", ProgressionConfig.MaxPlayDaysPerWeek },
            { "updatedAt", FieldValue.ServerTimestamp }
        }, SetOptions.MergeAll);

        // Fill pre-seeded sessionSlot1..4 (do not create parallel yyyy-MM-dd docs).
        int slot = ResolveSessionSlot(active, day.playedOn);
        var dayData = new Dictionary<string, object>
        {
            { "placeholder", false },
            { "sessionSlot", slot },
            { "playedOn", day.playedOn ?? string.Empty },
            { "phase", day.phase },
            { "mode", day.mode ?? ProgressionConfig.ModeUnguided },
            { "primaryScore", day.primaryScore },
            { "passed", day.passed },
            { "accuracy", day.accuracy },
            { "completionTimeSec", day.completionTimeSec },
            { "averageReactionMs", day.averageReactionMs },
            { "avgDeviationMm", day.avgDeviationMm },
            { "maxDeviationMm", day.maxDeviationMm },
            { "interceptionRate", day.interceptionRate },
            { "correct", day.correct },
            { "incorrect", day.incorrect },
            { "missed", day.missed },
            { "success", day.success },
            { "fail", day.fail },
            { "patternsCompleted", day.patternsCompleted },
            { "patternTotal", day.patternTotal },
            { "metricsJson", day.metricsJson ?? "{}" },
            { "savedAt", FieldValue.ServerTimestamp }
        };

        phaseRef.Collection("days").Document("sessionSlot" + slot)
            .SetAsync(dayData, SetOptions.MergeAll)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted)
                    Debug.LogWarning("[Firebase] Day save failed: " + task.Exception);
                else
                    Debug.Log("[Firebase] Session slot " + slot + " saved for phase " + day.phase + " (" + day.playedOn + ")");
            });
    }

    static int ResolveSessionSlot(PhaseWeekProgress week, string playedOn)
    {
        if (week != null && week.playDates != null && !string.IsNullOrEmpty(playedOn))
        {
            int index = week.playDates.IndexOf(playedOn);
            if (index >= 0)
                return Mathf.Clamp(index + 1, 1, ProgressionConfig.MaxPlayDaysPerWeek);
            return Mathf.Clamp(week.playDates.Count, 1, ProgressionConfig.MaxPlayDaysPerWeek);
        }

        return 1;
    }

    static void WriteModuleDoc(FirebaseFirestore db, string profileId, ModuleProgress module)
    {
        db.Collection(UsersCollection)
            .Document(profileId)
            .Collection(ModulesCollection)
            .Document(module.moduleId)
            .SetAsync(new Dictionary<string, object>
            {
                { "moduleId", module.moduleId },
                { "unlockedThroughPhase", module.unlockedThroughPhase },
                { "currentPhase", module.currentPhase },
                { "currentWeekStart", module.currentWeekStart ?? string.Empty },
                { "playDatesThisWeek", module.playDatesThisWeek ?? new List<string>() },
                { "updatedAt", FieldValue.ServerTimestamp }
            }, SetOptions.MergeAll);
    }

    static Dictionary<string, object> BuildEmptyPhaseFields(int phase)
    {
        return new Dictionary<string, object>
        {
            { "phase", phase },
            { "weekStart", string.Empty },
            { "playDates", new List<string>() },
            { "weekEvaluated", false },
            { "weekPassed", false },
            { "averageUnguidedScore", 0f },
            { "sessionSlots", ProgressionConfig.MaxPlayDaysPerWeek },
            { "updatedAt", FieldValue.ServerTimestamp }
        };
    }

    static Dictionary<string, object> BuildEmptyDayFields(int phase, int slot)
    {
        return new Dictionary<string, object>
        {
            { "placeholder", true },
            { "sessionSlot", slot },
            { "playedOn", string.Empty },
            { "phase", phase },
            { "mode", string.Empty },
            { "primaryScore", 0f },
            { "passed", false },
            { "accuracy", 0f },
            { "completionTimeSec", 0f },
            { "averageReactionMs", 0f },
            { "avgDeviationMm", 0f },
            { "maxDeviationMm", 0f },
            { "interceptionRate", 0f },
            { "correct", 0 },
            { "incorrect", 0 },
            { "missed", 0 },
            { "success", 0 },
            { "fail", 0 },
            { "patternsCompleted", 0 },
            { "patternTotal", 0 },
            { "metricsJson", "{}" },
            { "savedAt", FieldValue.ServerTimestamp }
        };
    }

    /// <summary>Legacy helper → day-overwrite progression.</summary>
    public static void PushSession(
        string profileId,
        string moduleId,
        int phase,
        string mode,
        bool passed,
        string playedOnYyyyMmDd,
        Dictionary<string, object> metrics = null)
    {
        float score = 0f;
        if (metrics != null)
        {
            if (metrics.TryGetValue("primaryScore", out object primary) && primary != null)
                float.TryParse(primary.ToString(), out score);
            else if (metrics.TryGetValue("accuracy", out object accuracy) && accuracy != null)
                float.TryParse(accuracy.ToString(), out score);
        }
        else if (passed)
        {
            score = ProgressionConfig.PassAverageForPhase(phase);
        }

        ProgressionService.RecordSession(
            profileId,
            moduleId,
            phase,
            mode,
            score,
            metrics,
            out _,
            out _);
    }

    static bool IsCurrentProfile(string profileId)
    {
        if (string.IsNullOrEmpty(profileId) || ProfileManager.Instance == null)
            return false;
        UserProfile cur = ProfileManager.Instance.CurrentProfile;
        return cur != null && string.Equals(cur.id, profileId, StringComparison.Ordinal);
    }

    static string GetUpdatedAtStamp(DocumentSnapshot doc)
    {
        if (doc == null || !doc.ContainsField("updatedAt"))
            return string.Empty;

        try
        {
            Timestamp ts = doc.GetValue<Timestamp>("updatedAt");
            return ts.ToDateTime().Ticks.ToString();
        }
        catch
        {
            try
            {
                object raw = doc.GetValue<object>("updatedAt");
                return raw != null ? raw.ToString() : string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }
    }

    static bool NeedsProgressPull(string profileId, string stamp)
    {
        if (string.IsNullOrEmpty(profileId))
            return false;
        if (progressPullInFlight.Contains(profileId) || progressQueued.Contains(profileId))
            return false;
        if (!progressPulledStamp.TryGetValue(profileId, out string prev))
            return true;
        // Empty stamp: pull once, then skip until we see a real stamp change.
        if (string.IsNullOrEmpty(stamp))
            return false;
        return !string.Equals(prev, stamp, StringComparison.Ordinal);
    }

    static void EnqueueProgressPull(string profileId, string stamp, bool prioritize)
    {
        if (string.IsNullOrEmpty(profileId))
            return;

        // Reserve stamp early so poll snapshots don't re-queue the same user.
        progressPulledStamp[profileId] = string.IsNullOrEmpty(stamp) ? "queued" : stamp;

        if (prioritize)
        {
            // Current profile: pull immediately (still deduped by in-flight set).
            PullCloudProgressAndSchedule(profileId);
            return;
        }

        if (progressQueued.Add(profileId))
            progressPullQueue.Enqueue(profileId);

        if (!progressQueueRunning && FirebaseBootstrap.Instance != null)
            FirebaseBootstrap.Instance.StartCoroutine(DrainProgressPullQueue());
        else if (!progressQueueRunning)
            PullCloudProgressAndSchedule(profileId);
    }

    static System.Collections.IEnumerator DrainProgressPullQueue()
    {
        progressQueueRunning = true;
        while (progressPullQueue.Count > 0)
        {
            string id = progressPullQueue.Dequeue();
            progressQueued.Remove(id);
            PullCloudProgressAndSchedule(id);
            // Spread main-thread Firebase callbacks across frames on Quest.
            yield return new WaitForSecondsRealtime(0.35f);
        }

        progressQueueRunning = false;
    }

    /// <summary>
    /// Force a progress refresh for one profile (e.g. on select). Ignores stamp cache.
    /// </summary>
    public static void RefreshProgressForProfile(string profileId)
    {
        if (string.IsNullOrEmpty(profileId))
            return;
        progressPulledStamp.Remove(profileId);
        progressPullInFlight.Remove(profileId);
        PullCloudProgressAndSchedule(profileId);
    }

    /// <summary>
    /// Download modules + session history + clinic schedule for one user into local PlayerPrefs.
    /// Shared clinic: Quest/Editor both see the same progress.
    /// </summary>
    public static void PullCloudProgressAndSchedule(string profileId)
    {
        if (!CanWrite() || string.IsNullOrEmpty(profileId))
            return;
        if (!progressPullInFlight.Add(profileId))
            return;

        var db = Db;
        if (db == null)
        {
            progressPullInFlight.Remove(profileId);
            return;
        }

        DocumentReference userRef = db.Collection(UsersCollection).Document(profileId);

        userRef.Collection(ModulesCollection).GetSnapshotAsync(Source.Server)
            .ContinueWithOnMainThread(modulesTask =>
            {
                if (modulesTask.IsFaulted || modulesTask.IsCanceled || modulesTask.Result == null)
                {
                    progressPullInFlight.Remove(profileId);
                    if (modulesTask.IsFaulted)
                        Debug.LogWarning("[Firebase] Progress pull failed for " + profileId + ": " + modulesTask.Exception);
                    return;
                }

                ProfileProgressState state = ProgressionService.Load(profileId) ?? ProgressionService.SeedLocal(profileId);
                ProgressionService.EnsureAllModules(state);

                var moduleDocs = new List<DocumentSnapshot>();
                foreach (DocumentSnapshot d in modulesTask.Result.Documents)
                    moduleDocs.Add(d);

                if (moduleDocs.Count == 0)
                {
                    ProgressionService.SaveLocal(state);
                    ProgressionService.MarkCloudSeededPublic(profileId);
                    PullClinicScheduleFromCloud(profileId);
                    progressPullInFlight.Remove(profileId);
                    return;
                }

                int pendingModules = moduleDocs.Count;
                for (int i = 0; i < moduleDocs.Count; i++)
                {
                    DocumentSnapshot moduleDoc = moduleDocs[i];
                    ModuleProgress module = ModuleProgressUtil.GetOrCreateModule(state, moduleDoc.Id);
                    module.unlockedThroughPhase = Mathf.Max(1, GetInt(moduleDoc, "unlockedThroughPhase", module.unlockedThroughPhase));
                    module.currentPhase = Mathf.Max(1, GetInt(moduleDoc, "currentPhase", module.currentPhase));
                    module.currentWeekStart = GetString(moduleDoc, "currentWeekStart", module.currentWeekStart ?? string.Empty);
                    module.playDatesThisWeek = GetStringList(moduleDoc, "playDatesThisWeek");

                    PullPhasesForModule(profileId, state, module, moduleDoc.Reference, () =>
                    {
                        pendingModules--;
                        if (pendingModules > 0)
                            return;

                        ProgressionService.SaveLocal(state);
                        ProgressionService.MarkCloudSeededPublic(profileId);
                        Debug.Log("[Firebase] Progress pulled for " + profileId);
                        PullClinicScheduleFromCloud(profileId);
                        progressPullInFlight.Remove(profileId);
                    });
                }
            });
    }

    static void PullPhasesForModule(
        string profileId,
        ProfileProgressState state,
        ModuleProgress module,
        DocumentReference moduleRef,
        Action onDone)
    {
        if (module == null || moduleRef == null)
        {
            onDone?.Invoke();
            return;
        }

        moduleRef.Collection("phases").GetSnapshotAsync(Source.Server)
            .ContinueWithOnMainThread(phasesTask =>
            {
                if (phasesTask.IsFaulted || phasesTask.Result == null)
                {
                    onDone?.Invoke();
                    return;
                }

                if (module.phaseWeeks == null)
                    module.phaseWeeks = new List<PhaseWeekProgress>();

                var phaseDocs = new List<DocumentSnapshot>();
                foreach (DocumentSnapshot d in phasesTask.Result.Documents)
                    phaseDocs.Add(d);

                if (phaseDocs.Count == 0)
                {
                    onDone?.Invoke();
                    return;
                }

                int pendingPhases = phaseDocs.Count;
                for (int p = 0; p < phaseDocs.Count; p++)
                {
                    DocumentSnapshot phaseDoc = phaseDocs[p];
                    int phase = GetInt(phaseDoc, "phase", 0);
                    if (phase <= 0)
                        int.TryParse(phaseDoc.Id, out phase);
                    if (phase <= 0)
                    {
                        pendingPhases--;
                        if (pendingPhases <= 0)
                            onDone?.Invoke();
                        continue;
                    }

                    PhaseWeekProgress week = null;
                    for (int i = 0; i < module.phaseWeeks.Count; i++)
                    {
                        if (module.phaseWeeks[i] != null && module.phaseWeeks[i].phase == phase)
                        {
                            week = module.phaseWeeks[i];
                            break;
                        }
                    }

                    if (week == null)
                    {
                        week = new PhaseWeekProgress { phase = phase };
                        module.phaseWeeks.Add(week);
                    }

                    week.weekStart = GetString(phaseDoc, "weekStart", week.weekStart ?? string.Empty);
                    week.playDates = GetStringList(phaseDoc, "playDates");
                    week.weekEvaluated = GetBool(phaseDoc, "weekEvaluated", week.weekEvaluated);
                    week.weekPassed = GetBool(phaseDoc, "weekPassed", week.weekPassed);
                    week.averageUnguidedScore = GetFloat(phaseDoc, "averageUnguidedScore", week.averageUnguidedScore);

                    PhaseWeekProgress weekCapture = week;
                    phaseDoc.Reference.Collection("days").GetSnapshotAsync(Source.Server)
                        .ContinueWithOnMainThread(daysTask =>
                        {
                            if (!daysTask.IsFaulted && daysTask.Result != null)
                                ApplyDaySlots(weekCapture, daysTask.Result);

                            pendingPhases--;
                            if (pendingPhases <= 0)
                            {
                                ProgressionService.SaveLocal(state);
                                onDone?.Invoke();
                            }
                        });
                }
            });
    }

    static void ApplyDaySlots(PhaseWeekProgress week, QuerySnapshot daysSnap)
    {
        if (week == null || daysSnap == null)
            return;

        if (week.days == null)
            week.days = new List<DaySessionSave>();

        while (week.days.Count < ProgressionConfig.MaxPlayDaysPerWeek)
            week.days.Add(new DaySessionSave { phase = week.phase });

        foreach (DocumentSnapshot dayDoc in daysSnap.Documents)
        {
            if (GetBool(dayDoc, "placeholder", true) &&
                string.IsNullOrEmpty(GetString(dayDoc, "playedOn", string.Empty)))
                continue;

            int slot = GetInt(dayDoc, "sessionSlot", 0);
            if (slot < 1 || slot > ProgressionConfig.MaxPlayDaysPerWeek)
            {
                string id = dayDoc.Id ?? string.Empty;
                if (id.StartsWith("sessionSlot", StringComparison.Ordinal))
                    int.TryParse(id.Substring("sessionSlot".Length), out slot);
            }

            if (slot < 1 || slot > ProgressionConfig.MaxPlayDaysPerWeek)
                continue;

            DaySessionSave day = week.days[slot - 1] ?? new DaySessionSave();
            day.phase = GetInt(dayDoc, "phase", week.phase);
            day.playedOn = GetString(dayDoc, "playedOn", day.playedOn ?? string.Empty);
            day.mode = GetString(dayDoc, "mode", day.mode ?? string.Empty);
            day.primaryScore = GetFloat(dayDoc, "primaryScore", day.primaryScore);
            day.passed = GetBool(dayDoc, "passed", day.passed);
            day.accuracy = GetFloat(dayDoc, "accuracy", day.accuracy);
            day.completionTimeSec = GetFloat(dayDoc, "completionTimeSec", day.completionTimeSec);
            day.averageReactionMs = GetFloat(dayDoc, "averageReactionMs", day.averageReactionMs);
            day.avgDeviationMm = GetFloat(dayDoc, "avgDeviationMm", day.avgDeviationMm);
            day.maxDeviationMm = GetFloat(dayDoc, "maxDeviationMm", day.maxDeviationMm);
            day.interceptionRate = GetFloat(dayDoc, "interceptionRate", day.interceptionRate);
            day.correct = GetInt(dayDoc, "correct", day.correct);
            day.incorrect = GetInt(dayDoc, "incorrect", day.incorrect);
            day.missed = GetInt(dayDoc, "missed", day.missed);
            day.success = GetInt(dayDoc, "success", day.success);
            day.fail = GetInt(dayDoc, "fail", day.fail);
            day.patternsCompleted = GetInt(dayDoc, "patternsCompleted", day.patternsCompleted);
            day.patternTotal = GetInt(dayDoc, "patternTotal", day.patternTotal);
            day.metricsJson = GetString(dayDoc, "metricsJson", day.metricsJson ?? "{}");
            week.days[slot - 1] = day;
        }
    }

    static void PullClinicScheduleFromCloud(string profileId)
    {
        var db = Db;
        if (db == null || string.IsNullOrEmpty(profileId))
            return;

        db.Collection(UsersCollection).Document(profileId).Collection("clinicSchedule")
            .GetSnapshotAsync(Source.Server)
            .ContinueWithOnMainThread(task =>
            {
                if (task.IsFaulted || task.IsCanceled || task.Result == null)
                    return;

                ClinicScheduleState state = ClinicScheduleService.Load(profileId)
                                           ?? new ClinicScheduleState { profileId = profileId };
                state.profileId = profileId;
                state.schemaVersion = ClinicScheduleState.CurrentSchema;
                if (state.modules == null)
                    state.modules = new List<ModuleClinicSchedule>();

                foreach (DocumentSnapshot doc in task.Result.Documents)
                {
                    string moduleId = GetString(doc, "moduleId", string.Empty);
                    string date = GetString(doc, "date", string.Empty);
                    if (string.IsNullOrEmpty(date))
                        continue;

                    ModuleClinicSchedule mod = null;
                    for (int i = 0; i < state.modules.Count; i++)
                    {
                        if (state.modules[i] != null &&
                            string.Equals(state.modules[i].moduleId, moduleId, StringComparison.Ordinal))
                        {
                            mod = state.modules[i];
                            break;
                        }
                    }

                    if (mod == null)
                    {
                        mod = new ModuleClinicSchedule
                        {
                            moduleId = moduleId,
                            days = new List<ClinicDayPlan>()
                        };
                        state.modules.Add(mod);
                    }

                    if (mod.days == null)
                        mod.days = new List<ClinicDayPlan>();

                    ClinicDayPlan day = null;
                    for (int i = 0; i < mod.days.Count; i++)
                    {
                        if (mod.days[i] != null &&
                            string.Equals(mod.days[i].date, date, StringComparison.Ordinal))
                        {
                            day = mod.days[i];
                            break;
                        }
                    }

                    if (day == null)
                    {
                        day = new ClinicDayPlan { date = date, moduleId = moduleId };
                        mod.days.Add(day);
                    }

                    string type = GetString(doc, "type", "rest").ToLowerInvariant();
                    day.type = type == "session" ? (int)ClinicDayPlanType.Session : (int)ClinicDayPlanType.Rest;
                    day.slot = GetInt(doc, "slot", day.slot);
                    day.phase = GetInt(doc, "phase", day.phase > 0 ? day.phase : 1);
                    day.moduleId = moduleId;
                }

                ClinicScheduleService.Save(state);
            });
    }

    static List<string> GetStringList(DocumentSnapshot doc, string field)
    {
        var list = new List<string>();
        if (doc == null || !doc.ContainsField(field))
            return list;

        try
        {
            List<object> raw = doc.GetValue<List<object>>(field);
            if (raw == null)
                return list;
            for (int i = 0; i < raw.Count; i++)
            {
                if (raw[i] != null)
                    list.Add(raw[i].ToString());
            }
        }
        catch
        {
            try
            {
                string[] arr = doc.GetValue<string[]>(field);
                if (arr != null)
                    list.AddRange(arr);
            }
            catch
            {
                // ignore type mismatch
            }
        }

        return list;
    }

    static float GetFloat(DocumentSnapshot doc, string field, float fallback)
    {
        if (doc == null || !doc.ContainsField(field))
            return fallback;

        try { return Convert.ToSingle(doc.GetValue<object>(field)); }
        catch { return fallback; }
    }

    static bool CanWrite()
    {
        return FirebaseBootstrap.Ready && !string.IsNullOrEmpty(FirebaseBootstrap.DeviceId);
    }

    static HashSet<string> LoadKnownRemoteIds()
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        string raw = PlayerPrefs.GetString(KnownRemoteIdsKey, string.Empty);
        if (string.IsNullOrEmpty(raw))
            return set;

        string[] parts = raw.Split(',');
        for (int i = 0; i < parts.Length; i++)
        {
            if (!string.IsNullOrEmpty(parts[i]))
                set.Add(parts[i]);
        }

        return set;
    }

    static void SaveKnownRemoteIds(HashSet<string> ids)
    {
        if (ids == null || ids.Count == 0)
        {
            PlayerPrefs.DeleteKey(KnownRemoteIdsKey);
            PlayerPrefs.Save();
            return;
        }

        PlayerPrefs.SetString(KnownRemoteIdsKey, string.Join(",", ids));
        PlayerPrefs.Save();
    }

    static void RememberKnownRemoteId(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;

        HashSet<string> set = LoadKnownRemoteIds();
        if (set.Add(id))
            SaveKnownRemoteIds(set);
    }

    static void ForgetKnownRemoteId(string id)
    {
        if (string.IsNullOrEmpty(id))
            return;

        HashSet<string> set = LoadKnownRemoteIds();
        if (set.Remove(id))
            SaveKnownRemoteIds(set);
    }

    static string GetString(DocumentSnapshot doc, string field, string fallback)
    {
        if (doc == null || !doc.ContainsField(field))
            return fallback;

        try
        {
            string value = doc.GetValue<string>(field);
            return value ?? fallback;
        }
        catch
        {
            try
            {
                object raw = doc.GetValue<object>(field);
                return raw != null ? raw.ToString() : fallback;
            }
            catch
            {
                return fallback;
            }
        }
    }

    static int GetInt(DocumentSnapshot doc, string field, int fallback)
    {
        if (doc == null || !doc.ContainsField(field))
            return fallback;

        try { return doc.GetValue<int>(field); }
        catch
        {
            try { return Convert.ToInt32(doc.GetValue<object>(field)); }
            catch { return fallback; }
        }
    }

    static bool GetBool(DocumentSnapshot doc, string field, bool fallback)
    {
        if (doc == null || !doc.ContainsField(field))
            return fallback;

        try { return doc.GetValue<bool>(field); }
        catch
        {
            try { return Convert.ToBoolean(doc.GetValue<object>(field)); }
            catch { return fallback; }
        }
    }
}
