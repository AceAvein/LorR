using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu popup: today's clinic schedule for the current profile.
/// Close = dismiss for this app session. Snooze = hide until next Manila day (local prefs).
/// Start Session = Unguided Simulation when Calendar would allow it.
/// </summary>
public class TodayScheduleNotifUI : MonoBehaviour
{
    public const string RootName = "TodayScheduleNotif";
    const string SnoozePrefsPrefix = "lorr_today_sched_snooze_";

    static readonly HashSet<string> SessionDismissed = new HashSet<string>();
    static readonly Color TitleInk = new Color(0.12f, 0.28f, 0.55f, 1f);
    static readonly Color BodyInk = new Color(0.1f, 0.18f, 0.32f, 1f);
    static readonly Color CloseBtn = new Color(0.16f, 0.34f, 0.62f, 1f);
    static readonly Color SnoozeBtn = new Color(0.28f, 0.30f, 0.36f, 1f);
    static readonly Color CalendarBtn = new Color(0.10f, 0.40f, 0.22f, 1f);
    static readonly Color StartSessionBtn = new Color(0.08f, 0.42f, 0.20f, 1f);

    // Larger Level-popup card so text/buttons stay readable inside the yellow border.
    const float CardW = 92f;
    const float CardH = 78f;
    const float ContentW = 74f;
    const float RowH = 8.0f;
    const float RowLabelW = 48f;
    const float StartBtnW = 20f;
    const float StartBtnX = 24f;

    [Serializable]
    class ModuleRow
    {
        public string moduleId;
        public GameObject go;
        public TMP_Text label;
        public Button playButton;
        public GameObject playGo;
    }

    public static TodayScheduleNotifUI Instance { get; private set; }

    GameObject panelRoot;
    TMP_Text titleText;
    TMP_Text subtitleText;
    TMP_Text summaryText;
    Transform rowsRoot;
    Button closeButton;
    Button snoozeButton;
    Button calendarButton;
    readonly List<ModuleRow> moduleRows = new List<ModuleRow>();
    string boundProfileId;
    string lastSeenProfileId;
    bool wired;
    Sprite cachedCardSprite;
    TMP_FontAsset cachedFont;
    Material cachedFontMat;
    Coroutine profilesChangedDebounce;
    bool emailSyncedThisShow;

    public static TodayScheduleNotifUI EnsureInScene()
    {
        TodayScheduleNotifUI existing = FindFirstObjectByType<TodayScheduleNotifUI>(FindObjectsInactive.Include);
        if (existing != null)
        {
            existing.gameObject.SetActive(true);
            existing.EnsureBuilt();
            return existing;
        }

        GameObject root = new GameObject(RootName, typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler),
            typeof(GraphicRaycaster), typeof(TodayScheduleNotifUI));
        TodayScheduleNotifUI ui = root.GetComponent<TodayScheduleNotifUI>();
        ui.BuildWorldCanvas();
        ui.EnsureBuilt();
        return ui;
    }

    void Awake()
    {
        Instance = this;
        EnsureBuilt();
        HideImmediate();
    }

    void OnEnable()
    {
        ProfileManager.ProfilesChanged -= OnProfilesChanged;
        ProfileManager.ProfilesChanged += OnProfilesChanged;
    }

    void OnDisable()
    {
        ProfileManager.ProfilesChanged -= OnProfilesChanged;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        ProfileManager.ProfilesChanged -= OnProfilesChanged;
    }

    void OnProfilesChanged()
    {
        // Firebase may apply many users in a burst — debounce so schedule UI does not rebuild N times.
        if (profilesChangedDebounce != null)
            StopCoroutine(profilesChangedDebounce);
        profilesChangedDebounce = StartCoroutine(DebouncedProfilesChanged());
    }

    IEnumerator DebouncedProfilesChanged()
    {
        yield return new WaitForSecondsRealtime(0.4f);
        profilesChangedDebounce = null;
        TryShowForCurrentProfile();
    }

    public void TryShowForCurrentProfile()
    {
        EnsureBuilt();

        if (!TryGetLoggedInPlayer(out UserProfile profile))
        {
            HideImmediate();
            lastSeenProfileId = null;
            return;
        }

        string profileId = profile.id;
        if (string.Equals(lastSeenProfileId, profileId, StringComparison.Ordinal))
            return;

        lastSeenProfileId = profileId;
        string today = ProgressionConfig.TodayManila();

        if (IsSnoozed(profileId, today) || SessionDismissed.Contains(DismissKey(profileId, today)))
        {
            HideImmediate();
            return;
        }

        Show(profile, today);
    }

    public void TryShowOnMenuBoot()
    {
        if (!TryGetLoggedInPlayer(out _))
        {
            HideImmediate();
            lastSeenProfileId = null;
            return;
        }

        if (!string.IsNullOrEmpty(lastSeenProfileId))
            return;
        TryShowForCurrentProfile();
    }

    /// <summary>Fresh install / no selected player → never show schedule notif.</summary>
    static bool TryGetLoggedInPlayer(out UserProfile profile)
    {
        profile = null;
        if (ProfileManager.Instance == null)
            return false;
        if (ProfileManager.Instance.Profiles == null || ProfileManager.Instance.Profiles.Count == 0)
            return false;

        profile = ProfileManager.Instance.CurrentProfile;
        if (profile == null)
            return false;
        if (string.IsNullOrEmpty(profile.id))
            return false;
        if (string.IsNullOrWhiteSpace(profile.name))
            return false;
        return true;
    }

    public void Show(UserProfile profile, string today)
    {
        if (profile == null ||
            string.IsNullOrEmpty(profile.id) ||
            string.IsNullOrWhiteSpace(profile.name) ||
            ProfileManager.Instance == null ||
            ProfileManager.Instance.Profiles == null ||
            ProfileManager.Instance.Profiles.Count == 0)
        {
            HideImmediate();
            return;
        }

        EnsureBuilt();
        // Memory cache only — preload should have warmed; light play-date maps if needed.
        ClinicScheduleService.EnsurePlayDateCaches(profile.id);
        if (!emailSyncedThisShow)
        {
            emailSyncedThisShow = true;
            ScheduleEmailClient.SyncSchedule(profile);
        }

        boundProfileId = profile.id;
        lastSeenProfileId = profile.id;

        if (titleText != null)
            titleText.text = "Today's schedule";
        if (subtitleText != null)
            subtitleText.text = BuildSubtitle(profile.name, today);

        RefreshModuleRows(profile.id, today, out int pendingSessions, out int restCount, out bool anyPlan);
        if (summaryText != null)
            summaryText.text = BuildSummary(pendingSessions, restCount, anyPlan);

        if (panelRoot != null)
            panelRoot.SetActive(true);
        transform.SetAsLastSibling();
    }

    public void HideImmediate()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);
    }

    public bool IsVisible => panelRoot != null && panelRoot.activeSelf;

    void OnClose()
    {
        DismissForSession(boundProfileId);
        HideImmediate();
    }

    void OnSnooze()
    {
        string today = ProgressionConfig.TodayManila();
        if (!string.IsNullOrEmpty(boundProfileId))
        {
            PlayerPrefs.SetString(SnoozePrefsPrefix + boundProfileId, today);
            PlayerPrefs.Save();
            DismissForSession(boundProfileId);
        }

        HideImmediate();
    }

    void OnOpenCalendar()
    {
        DismissForSession(boundProfileId);
        HideImmediate();

        ClinicCalendarUI calendar = ClinicCalendarUI.Instance ??
                                    FindFirstObjectByType<ClinicCalendarUI>(FindObjectsInactive.Include);
        if (calendar != null)
            calendar.Open();
    }

    void OnPlayModule(string moduleId)
    {
        if (string.IsNullOrEmpty(moduleId) || string.IsNullOrEmpty(boundProfileId))
            return;

        string today = ProgressionConfig.TodayManila();
        if (!TryResolvePlayable(boundProfileId, moduleId, today, out int phase))
            return;

        string sceneName = SceneNameForModule(moduleId);
        if (string.IsNullOrEmpty(sceneName))
            return;

        DismissForSession(boundProfileId);
        HideImmediate();

        string launchMode = GuidedFlowAssist.ModeForUnguidedLaunch(boundProfileId, moduleId, phase);
        string launchScene = GuidedFlowAssist.SceneForUnguidedLaunch(boundProfileId, moduleId, phase);
        if (string.IsNullOrEmpty(launchScene))
            launchScene = sceneName;
        ProgressionSessionContext.Set(moduleId, launchMode, phase);
        SceneManager.LoadScene(launchScene);
    }

    void RefreshModuleRows(string profileId, string today, out int pendingSessions, out int restCount, out bool anyPlan)
    {
        pendingSessions = 0;
        restCount = 0;
        anyPlan = false;
        EnsureModuleRows();

        for (int i = 0; i < moduleRows.Count; i++)
        {
            ModuleRow row = moduleRows[i];
            if (row == null || string.IsNullOrEmpty(row.moduleId))
                continue;

            ClinicDayPlan plan = ClinicScheduleService.GetModuleDayPlan(profileId, row.moduleId, today);
            ClinicDayMark mark = ClinicScheduleService.GetModuleMark(profileId, row.moduleId, today);
            string line = FormatModuleLine(profileId, row.moduleId, plan, mark,
                out bool pending, out bool rest, out bool planned);
            if (planned)
                anyPlan = true;
            if (pending)
                pendingSessions++;
            if (rest)
                restCount++;

            if (row.label != null)
                row.label.text = line;

            bool canPlay = TryResolvePlayable(profileId, row.moduleId, today, out _);
            if (row.playGo != null)
                row.playGo.SetActive(canPlay);
            if (row.playButton != null)
                row.playButton.interactable = canPlay;
        }

        if (!anyPlan && moduleRows.Count > 0 && moduleRows[0].label != null)
            moduleRows[0].label.text = "No training scheduled yet";
    }

    static bool TryResolvePlayable(string profileId, string moduleId, string today, out int playPhase)
    {
        playPhase = 1;
        if (string.IsNullOrEmpty(profileId) || string.IsNullOrEmpty(moduleId))
            return false;

        ModuleProgress module = ProgressionService.GetModule(profileId, moduleId);
        ClinicDayPlan plan = ClinicScheduleService.GetModuleDayPlan(profileId, moduleId, today);

        playPhase = plan != null && plan.phase > 0
            ? ProgressionConfig.ClampPhase(plan.phase)
            : ResolveModulePlayPhase(module);

        bool unlocked = ProgressionService.IsPhaseUnlocked(profileId, moduleId, playPhase);
        bool playedThisDate = ModuleFinishedOnDate(profileId, moduleId, playPhase, today);
        bool isMissed = plan != null &&
                        plan.missed &&
                        plan.type == (int)ClinicDayPlanType.Session;

        // Soft rest: Start still allowed today if gate says CanPlay (same as ClinicCalendarUI).
        if (!unlocked || playedThisDate || isMissed)
            return false;

        return ProgressionService.CanPlay(profileId, moduleId, playPhase, out _, out _);
    }

    static void DismissForSession(string profileId)
    {
        if (string.IsNullOrEmpty(profileId))
            return;
        SessionDismissed.Add(DismissKey(profileId, ProgressionConfig.TodayManila()));
    }

    static string DismissKey(string profileId, string today) => profileId + "|" + today;

    static bool IsSnoozed(string profileId, string today)
    {
        string saved = PlayerPrefs.GetString(SnoozePrefsPrefix + profileId, string.Empty);
        return string.Equals(saved, today, StringComparison.Ordinal);
    }

    static string BuildSubtitle(string playerName, string today)
    {
        string name = string.IsNullOrEmpty(playerName) ? "User" : playerName.Trim();
        string pretty = today;
        if (ProgressionConfig.TryParseDay(today, out DateTime day))
            pretty = day.ToString("ddd, MMM d", CultureInfo.InvariantCulture);
        return name + " · " + pretty;
    }

    static string FormatModuleLine(
        string profileId,
        string moduleId,
        ClinicDayPlan plan,
        ClinicDayMark mark,
        out bool pendingSession,
        out bool isRest,
        out bool hasPlan)
    {
        pendingSession = false;
        isRest = false;
        hasPlan = plan != null;
        string name = ModuleDisplayName(moduleId);

        if (plan == null)
            return name + " · —";

        int phase = ProgressionConfig.ClampPhase(plan.phase > 0 ? plan.phase : 1);
        bool unlocked = ProgressionService.IsPhaseUnlocked(profileId, moduleId, phase);

        if (plan.type == (int)ClinicDayPlanType.Rest)
        {
            isRest = true;
            string rest = name + " · Rest Day";
            if (mark == ClinicDayMark.CompletedEarly)
                rest += " · Done";
            else if (!unlocked)
                rest += " · Locked";
            return rest;
        }

        int session = plan.slot > 0 ? plan.slot : 1;
        string line = name + " · Phase " + phase + " · Session " + session;

        if (mark == ClinicDayMark.CompletedOnPlan || mark == ClinicDayMark.CompletedEarly)
            line += " · Done";
        else if (mark == ClinicDayMark.Missed)
            line += " · Missed";
        else if (!unlocked)
            line += " · Locked";
        else
            pendingSession = true;

        return line;
    }

    static string BuildSummary(int pendingSessions, int restCount, bool anyPlan)
    {
        if (!anyPlan)
            return "Open Calendar when you are ready to start.";
        if (pendingSessions > 0)
            return pendingSessions == 1
                ? "You have 1 session left today. Tap Start Session to begin."
                : "You have " + pendingSessions + " sessions left today. Tap Start Session to begin.";
        if (restCount > 0)
            return "Rest day. You can still start practice if it is allowed.";
        return "All planned sessions for today are done.";
    }

    static string ModuleDisplayName(string moduleId)
    {
        if (moduleId == ProgressionConfig.ReactionLight) return "Reaction Light";
        if (moduleId == ProgressionConfig.BallDrop) return "Ball Drop";
        if (moduleId == ProgressionConfig.ObjectPlacement) return "Object Placement";
        if (moduleId == ProgressionConfig.PenTrace) return "Pen Tracing";
        return moduleId;
    }

    static string SceneNameForModule(string moduleId)
    {
        if (moduleId == ProgressionConfig.ReactionLight) return "Reaction Light";
        if (moduleId == ProgressionConfig.BallDrop) return "Ball Drop";
        if (moduleId == ProgressionConfig.ObjectPlacement) return "Color Sort";
        if (moduleId == ProgressionConfig.PenTrace) return "Pen Control Tracing";
        return null;
    }

    static int ResolveModulePlayPhase(ModuleProgress module)
    {
        if (module == null)
            return 1;

        int unlocked = Math.Max(1, module.unlockedThroughPhase);
        int phase = ProgressionConfig.ClampPhase(module.currentPhase);
        if (phase < 1)
            phase = 1;
        if (phase > unlocked)
            phase = unlocked;

        if (module.phaseWeeks != null)
        {
            for (int i = 0; i < module.phaseWeeks.Count; i++)
            {
                PhaseWeekProgress week = module.phaseWeeks[i];
                if (week == null || week.phase != phase)
                    continue;
                if (week.weekPassed && phase < unlocked)
                    phase = ProgressionConfig.ClampPhase(phase + 1);
                break;
            }
        }

        return ProgressionConfig.ClampPhase(phase);
    }

    static bool ModuleFinishedOnDate(string profileId, string moduleId, int phase, string date)
    {
        ModuleProgress module = ProgressionService.GetModule(profileId, moduleId);
        if (module == null || module.phaseWeeks == null || string.IsNullOrEmpty(date))
            return false;

        phase = ProgressionConfig.ClampPhase(phase);
        for (int i = 0; i < module.phaseWeeks.Count; i++)
        {
            PhaseWeekProgress week = module.phaseWeeks[i];
            if (week == null || week.phase != phase || week.playDates == null)
                continue;
            for (int d = 0; d < week.playDates.Count; d++)
            {
                if (string.Equals(week.playDates[d], date, StringComparison.Ordinal))
                    return true;
            }
        }

        return false;
    }

    void EnsureBuilt()
    {
        if (transform.Find("Panel") == null)
            BuildHierarchy();

        CacheRefs();
        ApplyReadableButtons();
        EnsureModuleRows();
        ApplyCardLayout();
        if (!wired)
        {
            WireButtons();
            wired = true;
        }
    }

    public static void ConfigureWorldCanvas(GameObject root)
    {
        if (root == null)
            return;

        if (root.GetComponent<RectTransform>() == null)
            root.AddComponent<RectTransform>();
        if (root.GetComponent<Canvas>() == null)
            root.AddComponent<Canvas>();
        if (root.GetComponent<CanvasScaler>() == null)
            root.AddComponent<CanvasScaler>();
        if (root.GetComponent<GraphicRaycaster>() == null)
            root.AddComponent<GraphicRaycaster>();

        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(80f, 112f);
        rt.anchoredPosition = new Vector2(-0.004f, 1.16f);
        rt.localPosition = new Vector3(-0.004f, 1.16f, 0.95f);
        rt.localScale = new Vector3(0.012f, 0.012f, 0.012f);

        Canvas canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = 40;
        canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1
                                         | AdditionalCanvasShaderChannels.Normal
                                         | AdditionalCanvasShaderChannels.Tangent;

        CanvasScaler scaler = root.GetComponent<CanvasScaler>();
        scaler.dynamicPixelsPerUnit = 4f;
        scaler.referencePixelsPerUnit = 100f;

        TodayScheduleNotifUI ui = root.GetComponent<TodayScheduleNotifUI>();
        if (ui != null)
            ui.CopyTrackedDeviceRaycasterIfPossible();
    }

    public void BuildWorldCanvas()
    {
        ConfigureWorldCanvas(gameObject);
    }

    public void CopyTrackedDeviceRaycasterIfPossible()
    {
        GameObject profileWindow = GameObject.Find("Profile_Window");
        if (profileWindow == null)
            return;

        MonoBehaviour[] behaviours = profileWindow.GetComponents<MonoBehaviour>();
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour mb = behaviours[i];
            if (mb == null)
                continue;
            string typeName = mb.GetType().Name;
            if (typeName.IndexOf("TrackedDevice", StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            if (GetComponent(mb.GetType()) == null)
                gameObject.AddComponent(mb.GetType());
        }
    }

    public void BuildHierarchy()
    {
        Transform existing = transform.Find("Panel");
        if (existing != null)
        {
            if (Application.isPlaying)
                Destroy(existing.gameObject);
            else
                DestroyImmediate(existing.gameObject);
        }

        wired = false;
        moduleRows.Clear();
        TryCopyConfirmStyle(out cachedCardSprite, out cachedFont, out cachedFontMat);

        panelRoot = new GameObject("Panel", typeof(RectTransform));
        panelRoot.transform.SetParent(transform, false);
        StretchFull((RectTransform)panelRoot.transform);

        Image shade = CreateImage("Shade", panelRoot.transform, new Color(0.05f, 0.15f, 0.35f, 0.45f), null);
        StretchFull(shade.rectTransform);
        shade.raycastTarget = true;

        Image card = CreateImage("Card", panelRoot.transform, new Color(0.93f, 0.96f, 1f, 1f), cachedCardSprite);
        RectTransform cardRt = card.rectTransform;
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(CardW, CardH);
        cardRt.anchoredPosition = Vector2.zero;

        titleText = CreateText("Title", cardRt, "Today's schedule", 3.6f, TitleInk, cachedFont, cachedFontMat, FontStyles.Bold);
        subtitleText = CreateText("Subtitle", cardRt, "User · Today", 2.5f, BodyInk, cachedFont, cachedFontMat, FontStyles.Normal);

        GameObject rowsGo = new GameObject("Rows", typeof(RectTransform));
        rowsGo.transform.SetParent(cardRt, false);
        rowsRoot = rowsGo.transform;

        summaryText = CreateText("Summary", cardRt, "", 2.2f, TitleInk, cachedFont, cachedFontMat, FontStyles.Italic);

        closeButton = CreateButton("Close", cardRt, "Close", CloseBtn, cachedCardSprite, cachedFont, cachedFontMat);
        snoozeButton = CreateButton("Snooze", cardRt, "Snooze", SnoozeBtn, cachedCardSprite, cachedFont, cachedFontMat);
        calendarButton = CreateButton("Calendar", cardRt, "Calendar", CalendarBtn, cachedCardSprite, cachedFont, cachedFontMat);

        BuildModuleRowObjects();
        ApplyCardLayout();
        panelRoot.SetActive(true);
        CacheRefs();
        WireButtons();
        wired = true;
    }

    /// <summary>Reposition card contents inside the Level-popup border (also fixes crowded baked hierarchies).</summary>
    void ApplyCardLayout()
    {
        Transform card = transform.Find("Panel/Card");
        if (card == null)
            return;

        RectTransform cardRt = card as RectTransform;
        if (cardRt != null)
            cardRt.sizeDelta = new Vector2(CardW, CardH);

        if (titleText != null)
        {
            SetRect(titleText.rectTransform, 0f, 30f, ContentW, 6f);
            titleText.fontSize = 3.6f;
        }

        if (subtitleText != null)
        {
            SetRect(subtitleText.rectTransform, 0f, 24f, ContentW, 4.5f);
            subtitleText.fontSize = 2.5f;
        }

        if (rowsRoot == null)
            rowsRoot = card.Find("Rows");
        if (rowsRoot != null)
            SetRect((RectTransform)rowsRoot, 0f, 3f, ContentW, RowH * 4f + 2f);

        if (summaryText != null)
        {
            SetRect(summaryText.rectTransform, 0f, -19f, ContentW, 5.5f);
            summaryText.fontSize = 2.2f;
            summaryText.textWrappingMode = TextWrappingModes.Normal;
            summaryText.alignment = TextAlignmentOptions.Center;
        }

        if (closeButton != null)
            SetRect((RectTransform)closeButton.transform, -22f, -28.5f, 18f, 7.5f);
        if (snoozeButton != null)
            SetRect((RectTransform)snoozeButton.transform, 0f, -28.5f, 18f, 7.5f);
        if (calendarButton != null)
            SetRect((RectTransform)calendarButton.transform, 22f, -28.5f, 18f, 7.5f);

        ApplyRowLayout();
    }

    void ApplyRowLayout()
    {
        if (moduleRows.Count == 0)
            return;

        float top = (moduleRows.Count - 1) * 0.5f * RowH;
        for (int i = 0; i < moduleRows.Count; i++)
        {
            ModuleRow row = moduleRows[i];
            if (row == null || row.go == null)
                continue;

            float y = top - i * RowH;
            SetRect((RectTransform)row.go.transform, 0f, y, ContentW, RowH - 0.6f);

            if (row.label != null)
            {
                SetRect(row.label.rectTransform, -StartBtnW * 0.55f, 0f, RowLabelW, RowH - 1f);
                row.label.alignment = TextAlignmentOptions.MidlineLeft;
                row.label.fontSize = 2.3f;
                row.label.textWrappingMode = TextWrappingModes.NoWrap;
                row.label.overflowMode = TextOverflowModes.Ellipsis;
                row.label.margin = new Vector4(0.5f, 0f, 0.5f, 0f);
            }

            if (row.playButton != null)
            {
                row.playButton.gameObject.name = "StartSession";
                SetRect((RectTransform)row.playButton.transform, StartBtnX, 0f, StartBtnW, 5.6f);
                TMP_Text startLabel = row.playButton.GetComponentInChildren<TMP_Text>(true);
                if (startLabel != null)
                {
                    startLabel.text = "Start Session";
                    startLabel.fontSize = 2.0f;
                    startLabel.enableAutoSizing = true;
                    startLabel.fontSizeMin = 1.5f;
                    startLabel.fontSizeMax = 2.1f;
                }
            }
        }
    }

    void EnsureModuleRows()
    {
        Transform card = transform.Find("Panel/Card");
        if (card == null)
            return;

        // Hide legacy Body text if present from earlier bake.
        Transform body = card.Find("Body");
        if (body != null)
            body.gameObject.SetActive(false);

        if (rowsRoot == null)
        {
            Transform existingRows = card.Find("Rows");
            if (existingRows != null)
                rowsRoot = existingRows;
            else
            {
                GameObject rowsGo = new GameObject("Rows", typeof(RectTransform));
                rowsGo.transform.SetParent(card, false);
                rowsRoot = rowsGo.transform;
            }
        }

        if (cachedFont == null)
            TryCopyConfirmStyle(out cachedCardSprite, out cachedFont, out cachedFontMat);

        if (moduleRows.Count != ProgressionConfig.AllModules.Length)
        {
            if (rowsRoot.childCount == 0)
                BuildModuleRowObjects();
            else
                CacheModuleRowsFromHierarchy();
        }

        ApplyRowLayout();
    }

    void BuildModuleRowObjects()
    {
        moduleRows.Clear();
        if (rowsRoot == null)
            return;

        for (int i = rowsRoot.childCount - 1; i >= 0; i--)
        {
            Transform child = rowsRoot.GetChild(i);
            if (Application.isPlaying)
                Destroy(child.gameObject);
            else
                DestroyImmediate(child.gameObject);
        }

        string[] modules = ProgressionConfig.AllModules;
        for (int i = 0; i < modules.Length; i++)
        {
            string moduleId = modules[i];

            GameObject rowGo = new GameObject("Row_" + moduleId, typeof(RectTransform));
            rowGo.transform.SetParent(rowsRoot, false);

            TMP_Text label = CreateText("Label", rowGo.transform, ModuleDisplayName(moduleId), 2.3f, BodyInk,
                cachedFont, cachedFontMat, FontStyles.Normal);
            label.alignment = TextAlignmentOptions.MidlineLeft;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;

            Button play = CreateButton("StartSession", rowGo.transform, "Start Session", StartSessionBtn,
                cachedCardSprite, cachedFont, cachedFontMat);
            TMP_Text startLabel = play.GetComponentInChildren<TMP_Text>(true);
            if (startLabel != null)
            {
                startLabel.fontSize = 2.0f;
                startLabel.enableAutoSizing = true;
                startLabel.fontSizeMin = 1.5f;
                startLabel.fontSizeMax = 2.1f;
            }

            string capturedId = moduleId;
            play.onClick.RemoveAllListeners();
            play.onClick.AddListener(() => OnPlayModule(capturedId));
            play.gameObject.SetActive(false);

            moduleRows.Add(new ModuleRow
            {
                moduleId = moduleId,
                go = rowGo,
                label = label,
                playButton = play,
                playGo = play.gameObject
            });
        }

        ApplyRowLayout();
    }

    void CacheModuleRowsFromHierarchy()
    {
        moduleRows.Clear();
        if (rowsRoot == null)
            return;

        string[] modules = ProgressionConfig.AllModules;
        for (int i = 0; i < modules.Length; i++)
        {
            string moduleId = modules[i];
            Transform rowT = rowsRoot.Find("Row_" + moduleId);
            if (rowT == null && i < rowsRoot.childCount)
                rowT = rowsRoot.GetChild(i);
            if (rowT == null)
                continue;

            Transform startT = rowT.Find("StartSession");
            if (startT == null)
                startT = rowT.Find("Play");
            Button play = startT != null
                ? startT.GetComponent<Button>()
                : rowT.GetComponentInChildren<Button>(true);
            TMP_Text label = rowT.Find("Label") != null
                ? rowT.Find("Label").GetComponent<TMP_Text>()
                : null;
            if (label == null)
            {
                TMP_Text[] texts = rowT.GetComponentsInChildren<TMP_Text>(true);
                for (int t = 0; t < texts.Length; t++)
                {
                    if (play != null && texts[t].transform.IsChildOf(play.transform))
                        continue;
                    label = texts[t];
                    break;
                }
            }

            string capturedId = moduleId;
            if (play != null)
            {
                play.onClick.RemoveAllListeners();
                play.onClick.AddListener(() => OnPlayModule(capturedId));
            }

            moduleRows.Add(new ModuleRow
            {
                moduleId = moduleId,
                go = rowT.gameObject,
                label = label,
                playButton = play,
                playGo = play != null ? play.gameObject : null
            });
        }

        ApplyRowLayout();
    }

    void CacheRefs()
    {
        if (panelRoot == null)
        {
            Transform panel = transform.Find("Panel");
            if (panel != null)
                panelRoot = panel.gameObject;
        }

        if (titleText == null)
            titleText = transform.Find("Panel/Card/Title")?.GetComponent<TMP_Text>();
        if (subtitleText == null)
            subtitleText = transform.Find("Panel/Card/Subtitle")?.GetComponent<TMP_Text>();
        if (summaryText == null)
            summaryText = transform.Find("Panel/Card/Summary")?.GetComponent<TMP_Text>();
        if (closeButton == null)
            closeButton = transform.Find("Panel/Card/Close")?.GetComponent<Button>();
        if (snoozeButton == null)
            snoozeButton = transform.Find("Panel/Card/Snooze")?.GetComponent<Button>();
        if (calendarButton == null)
            calendarButton = transform.Find("Panel/Card/Calendar")?.GetComponent<Button>();
        if (rowsRoot == null)
            rowsRoot = transform.Find("Panel/Card/Rows");
    }

    void ApplyReadableButtons()
    {
        PaintButton(closeButton, CloseBtn);
        PaintButton(snoozeButton, SnoozeBtn);
        PaintButton(calendarButton, CalendarBtn);
    }

    static void PaintButton(Button button, Color color)
    {
        if (button == null)
            return;

        Image image = button.GetComponent<Image>();
        if (image != null)
            image.color = color;

        TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);
        if (label != null)
            label.color = Color.white;
    }

    void WireButtons()
    {
        if (closeButton != null)
        {
            closeButton.onClick.RemoveAllListeners();
            closeButton.onClick.AddListener(OnClose);
        }

        if (snoozeButton != null)
        {
            snoozeButton.onClick.RemoveAllListeners();
            snoozeButton.onClick.AddListener(OnSnooze);
        }

        if (calendarButton != null)
        {
            calendarButton.onClick.RemoveAllListeners();
            calendarButton.onClick.AddListener(OnOpenCalendar);
        }
    }

    static void TryCopyConfirmStyle(out Sprite cardSprite, out TMP_FontAsset font, out Material fontMat)
    {
        cardSprite = null;
        font = null;
        fontMat = null;

#if UNITY_EDITOR
        if (!Application.isPlaying)
        {
            Sprite levelPopup = UnityEditor.AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Hyper_Casual_UI/Sprites/Panel_Sprites/Level popup.png");
            if (levelPopup != null)
                cardSprite = levelPopup;
        }
#endif

        Transform confirm = FindDeepByName("ConfirmCard");
        if (confirm == null)
            confirm = FindDeepByName("Confirm");
        if (confirm != null)
        {
            if (cardSprite == null)
            {
                Image img = confirm.GetComponent<Image>();
                if (img != null)
                    cardSprite = img.sprite;
            }

            TMP_Text sample = confirm.GetComponentInChildren<TMP_Text>(true);
            if (sample != null)
            {
                font = sample.font;
                fontMat = sample.fontSharedMaterial;
            }
        }

        if (font == null)
        {
            TMP_Text any = UnityEngine.Object.FindFirstObjectByType<TMP_Text>(FindObjectsInactive.Include);
            if (any != null)
            {
                font = any.font;
                fontMat = any.fontSharedMaterial;
            }
        }
    }

    static Transform FindDeepByName(string name)
    {
        Transform[] all = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t.name != name)
                continue;
            if (t.gameObject.scene.IsValid())
                return t;
        }

        return null;
    }

    static Image CreateImage(string name, Transform parent, Color color, Sprite sprite)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        Image image = go.GetComponent<Image>();
        image.color = color;
        image.sprite = sprite;
        image.type = Image.Type.Simple;
        image.raycastTarget = true;
        return image;
    }

    static TMP_Text CreateText(
        string name,
        Transform parent,
        string text,
        float size,
        Color color,
        TMP_FontAsset font,
        Material fontMat,
        FontStyles style)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
        go.transform.SetParent(parent, false);
        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = size;
        tmp.fontSizeMin = size * 0.7f;
        tmp.fontSizeMax = size;
        tmp.color = color;
        tmp.fontStyle = style;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        if (font != null)
            tmp.font = font;
        if (fontMat != null)
            tmp.fontSharedMaterial = fontMat;
        return tmp;
    }

    static Button CreateButton(
        string name,
        Transform parent,
        string label,
        Color color,
        Sprite sprite,
        TMP_FontAsset font,
        Material fontMat)
    {
        Image bg = CreateImage(name, parent, color, sprite);
        Button button = bg.gameObject.AddComponent<Button>();
        button.targetGraphic = bg;

        TMP_Text text = CreateText("Label", bg.transform, label, 2.4f, Color.white, font, fontMat, FontStyles.Bold);
        StretchFull(text.rectTransform);
        text.alignment = TextAlignmentOptions.Center;
        return button;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    static void SetRect(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(x, y);
        rt.sizeDelta = new Vector2(w, h);
        rt.localScale = Vector3.one;
    }
}
