using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menu popup: today's clinic schedule for the current profile.
/// Close = dismiss for this app session. Snooze = hide until next Manila day (local prefs).
/// Visual style mirrors Profile_Window ConfirmCard.
/// </summary>
public class TodayScheduleNotifUI : MonoBehaviour
{
    public const string RootName = "TodayScheduleNotif";
    const string SnoozePrefsPrefix = "lorr_today_sched_snooze_";

    static readonly HashSet<string> SessionDismissed = new HashSet<string>();
    static readonly Color TitleInk = new Color(0.12f, 0.28f, 0.55f, 1f);
    static readonly Color BodyInk = new Color(0.1f, 0.18f, 0.32f, 1f);
    static readonly Color CloseBtn = new Color(0.35f, 0.55f, 0.85f, 1f);
    static readonly Color SnoozeBtn = new Color(0.55f, 0.55f, 0.62f, 1f);
    static readonly Color CalendarBtn = new Color(0.22f, 0.62f, 0.38f, 1f);

    public static TodayScheduleNotifUI Instance { get; private set; }

    GameObject panelRoot;
    TMP_Text titleText;
    TMP_Text subtitleText;
    TMP_Text bodyText;
    TMP_Text summaryText;
    Button closeButton;
    Button snoozeButton;
    Button calendarButton;
    string boundProfileId;
    string lastSeenProfileId;
    bool wired;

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
        TryShowForCurrentProfile();
    }

    /// <summary>
    /// Show when the active profile changes (or first resolve on Menu boot).
    /// Skips if snoozed today or closed earlier this app session.
    /// </summary>
    public void TryShowForCurrentProfile()
    {
        EnsureBuilt();

        UserProfile profile = ProfileManager.Instance != null ? ProfileManager.Instance.CurrentProfile : null;
        string profileId = profile != null ? profile.id : null;
        if (string.IsNullOrEmpty(profileId))
        {
            HideImmediate();
            lastSeenProfileId = null;
            return;
        }

        // Only react when the selected profile identity changes (avoids Firebase refresh spam).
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

    /// <summary>Menu boot: show if ProfilesChanged has not already handled this profile.</summary>
    public void TryShowOnMenuBoot()
    {
        if (!string.IsNullOrEmpty(lastSeenProfileId))
            return;
        TryShowForCurrentProfile();
    }

    public void Show(UserProfile profile, string today)
    {
        if (profile == null)
            return;

        EnsureBuilt();
        ClinicScheduleService.EnsureSchedule(profile.id);

        boundProfileId = profile.id;
        lastSeenProfileId = profile.id;

        titleText.text = "Today's schedule";
        subtitleText.text = BuildSubtitle(profile.name, today);
        bodyText.text = BuildBody(profile.id, today, out int pendingSessions, out int restCount, out bool anyPlan);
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
        string name = string.IsNullOrEmpty(playerName) ? "Player" : playerName.Trim();
        string pretty = today;
        if (ProgressionConfig.TryParseDay(today, out DateTime day))
            pretty = day.ToString("ddd, MMM d", CultureInfo.InvariantCulture);
        return name + " · " + pretty;
    }

    static string BuildBody(string profileId, string today, out int pendingSessions, out int restCount, out bool anyPlan)
    {
        pendingSessions = 0;
        restCount = 0;
        anyPlan = false;
        var sb = new StringBuilder(256);

        string[] modules = ProgressionConfig.AllModules;
        for (int i = 0; i < modules.Length; i++)
        {
            string moduleId = modules[i];
            ClinicDayPlan plan = ClinicScheduleService.GetModuleDayPlan(profileId, moduleId, today);
            ClinicDayMark mark = ClinicScheduleService.GetModuleMark(profileId, moduleId, today);

            string line = FormatModuleLine(profileId, moduleId, plan, mark,
                out bool pending, out bool rest, out bool planned);
            if (planned)
                anyPlan = true;
            if (pending)
                pendingSessions++;
            if (rest)
                restCount++;

            if (sb.Length > 0)
                sb.Append('\n');
            sb.Append("• ").Append(line);
        }

        if (!anyPlan)
            return "• No training scheduled yet";

        return sb.ToString();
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
                ? "You have 1 session left today."
                : "You have " + pendingSessions + " sessions left today.";
        if (restCount > 0)
            return "Rest day across modules — light practice still allowed if unlocked.";
        return "All planned sessions for today are done.";
    }

    static string ModuleDisplayName(string moduleId)
    {
        if (moduleId == ProgressionConfig.ReactionLight) return "Reaction Light";
        if (moduleId == ProgressionConfig.BallDrop) return "Ball Drop";
        if (moduleId == ProgressionConfig.ObjectPlacement) return "Object Placement";
        if (moduleId == ProgressionConfig.PenTrace) return "Pen Trace";
        return moduleId;
    }

    void EnsureBuilt()
    {
        if (transform.Find("Panel") == null)
            BuildHierarchy();

        CacheRefs();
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

    /// <summary>Rebuild Panel/Card hierarchy (safe to call from editor builder).</summary>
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
        TryCopyConfirmStyle(out Sprite cardSprite, out TMP_FontAsset font, out Material fontMat);

        panelRoot = new GameObject("Panel", typeof(RectTransform));
        panelRoot.transform.SetParent(transform, false);
        StretchFull((RectTransform)panelRoot.transform);

        Image shade = CreateImage("Shade", panelRoot.transform, new Color(0.05f, 0.15f, 0.35f, 0.45f), null);
        StretchFull(shade.rectTransform);
        shade.raycastTarget = true;

        Image card = CreateImage("Card", panelRoot.transform, new Color(0.93f, 0.96f, 1f, 1f), cardSprite);
        RectTransform cardRt = card.rectTransform;
        cardRt.anchorMin = new Vector2(0.5f, 0.5f);
        cardRt.anchorMax = new Vector2(0.5f, 0.5f);
        cardRt.pivot = new Vector2(0.5f, 0.5f);
        cardRt.sizeDelta = new Vector2(56f, 42f);
        cardRt.anchoredPosition = Vector2.zero;

        titleText = CreateText("Title", cardRt, "Today's schedule", 3.0f, TitleInk, font, fontMat, FontStyles.Bold);
        SetRect(titleText.rectTransform, 0f, 16.5f, 50f, 5f);

        subtitleText = CreateText("Subtitle", cardRt, "Player · Today", 2.2f, BodyInk, font, fontMat, FontStyles.Normal);
        SetRect(subtitleText.rectTransform, 0f, 12.5f, 50f, 4f);

        bodyText = CreateText("Body", cardRt, "• …", 2.15f, BodyInk, font, fontMat, FontStyles.Normal);
        SetRect(bodyText.rectTransform, 0f, 1.5f, 50f, 18f);
        bodyText.alignment = TextAlignmentOptions.TopLeft;
        bodyText.textWrappingMode = TextWrappingModes.Normal;

        summaryText = CreateText("Summary", cardRt, "", 2.0f, TitleInk, font, fontMat, FontStyles.Italic);
        SetRect(summaryText.rectTransform, 0f, -9.5f, 50f, 4.5f);

        closeButton = CreateButton("Close", cardRt, "Close", CloseBtn, cardSprite, font, fontMat);
        SetRect((RectTransform)closeButton.transform, -16f, -15.5f, 15f, 6.5f);

        snoozeButton = CreateButton("Snooze", cardRt, "Snooze", SnoozeBtn, cardSprite, font, fontMat);
        SetRect((RectTransform)snoozeButton.transform, 0f, -15.5f, 15f, 6.5f);

        calendarButton = CreateButton("Calendar", cardRt, "Calendar", CalendarBtn, cardSprite, font, fontMat);
        SetRect((RectTransform)calendarButton.transform, 16f, -15.5f, 15f, 6.5f);

        // Keep Panel visible in Hierarchy/Scene view for design edits; runtime Awake hides it.
        panelRoot.SetActive(true);
        CacheRefs();
        WireButtons();
        wired = true;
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
        if (bodyText == null)
            bodyText = transform.Find("Panel/Card/Body")?.GetComponent<TMP_Text>();
        if (summaryText == null)
            summaryText = transform.Find("Panel/Card/Summary")?.GetComponent<TMP_Text>();
        if (closeButton == null)
            closeButton = transform.Find("Panel/Card/Close")?.GetComponent<Button>();
        if (snoozeButton == null)
            snoozeButton = transform.Find("Panel/Card/Snooze")?.GetComponent<Button>();
        if (calendarButton == null)
            calendarButton = transform.Find("Panel/Card/Calendar")?.GetComponent<Button>();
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

        TMP_Text text = CreateText("Label", bg.transform, label, 2.2f, Color.white, font, fontMat, FontStyles.Bold);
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
