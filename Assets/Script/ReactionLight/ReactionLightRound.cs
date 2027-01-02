using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ReactionLightRound : MonoBehaviour
{
    public static ReactionLightRound Instance { get; private set; }

    public int greenHits { get; private set; }
    public int redHits { get; private set; }
    public int setsCleared { get; private set; }
    public int timeLeft { get; private set; }
    public int ActivePhase { get; private set; } = 1;

    const float SetBonus = 2f;
    const float RedPenalty = 2f;
    const int Columns = 4;
    const int Rows = 3;
    const float Pressed = 0.55f;

    enum LightKind
    {
        Red,
        Green,
        Blue,
        Yellow
    }

    class Target
    {
        public Transform transform;
        public Renderer renderer;
        public Material material;
        public LightKind kind;
        public float radius;
        public ReactionLightInputNeed required;
        public bool isLive;
        public bool isDistractor;
        public int column;
    }

    readonly List<Target> balls = new List<Target>();
    readonly HashSet<Target> touching = new HashSet<Target>();
    readonly List<Target> liveTargets = new List<Target>();
    readonly List<SetRecord> records = new List<SetRecord>();

    GameObject objectiveScreen;
    GameObject selectHand;
    GameObject countdownScreen;
    TMP_Text countdownText;
    readonly List<TMP_Text> levelValues = new List<TMP_Text>();
    readonly List<TMP_Text> timerValues = new List<TMP_Text>();
    readonly List<TMP_Text> setValues = new List<TMP_Text>();
    GameObject leftWristHud;
    GameObject rightWristHud;
    InputAction grip;
    InputAction trigger;
    Transform fingerTip;
    bool useRightHand;
    bool countingDown;
    bool running;
    int setIndex;
    int setTotal = 3;
    int announcedTier = -1;
    float timeRemaining;
    float setEndsAt;
    float flashEndsAt;
    float setStartedAt;
    float roundStartedAt;
    bool setOpen;
    bool flashOpen;
    float wordHideAt;
    GameObject wordGreat;
    GameObject wordWrong;
    GameObject wordOops;
    ReactionLightBoard boardUi;
    bool wordUiCached;
    ReactionLightPhaseSettings phaseSettings;
    string inputFlash;
    float inputFlashUntil;
    int flashMisses;
    float flashStartedAt;
    float hitReactionSum;
    int hitReactionCount;

    bool guidedLessonShell;
    bool guidedAwaitingTutorial;
    bool guidedLastTutorialSuccess;
    bool guidedLastWasMiss;
    bool guidedAwaitingStartButton;
    bool guidedAwaitingGesture;
    ReactionLightInputNeed guidedGestureNeed = ReactionLightInputNeed.Any;
    float guidedGestureHeldFor;
    const float GuidedGestureHoldSeconds = 0.55f;
    readonly List<GameObject> tutorialNotes = new List<GameObject>();
    bool hudTextsResolved;
    bool wristHudsResolved;
    string lastHudLevel;
    bool guidedLastWasDistraction;
    bool lastBlueFamily;

    static readonly Color Red = new Color(0.85f, 0.08f, 0.08f);
    static readonly Color Green = new Color(0.1f, 0.9f, 0.2f);
    static readonly Color Blue = new Color(0.15f, 0.45f, 1f);
    static readonly Color Yellow = new Color(1f, 0.85f, 0.12f);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreate(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryCreate(scene);
    }

    static void TryCreate(Scene scene)
    {
        if (!scene.IsValid() || !ModuleScenes.IsReactionLight(scene.name))
            return;

        // Legacy Guided * scene skipped; same-scene Guided uses ReactionLightGuidedLesson.
        if (ModuleScenes.IsGuided(scene.name) && !ReactionLightGuidedMode.IsActive)
            return;

        if (Instance != null)
            return;

        GameObject host = new GameObject("ReactionLightRound");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ReactionLightRound>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        FindBalls();
        FindScreens();
        PaintAll(LightKind.Red);
        SetBallsVisible(false);
        WireButtons();
        EnsureWorldStartButton();
        HideWord();
        SetNamedActive("ResultsScreen", false);
        ClearPlaceholderHud();
        ShowObjective();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        ClearTutorialNotes();
        grip?.Dispose();
        trigger?.Dispose();
    }

    void Update()
    {
        if (GamePauseMenu.IsFrozen)
            return;

        // Clear Great/Wrong → Ready even during intro (round not running yet).
        HideWordIfDue();

        if (!string.IsNullOrEmpty(inputFlash) && Time.time >= inputFlashUntil)
        {
            inputFlash = null;
            RefreshHud();
        }

        if (!running)
            return;

        if (guidedLessonShell)
        {
            // Tutorial: no flash timeout — wait until the player succeeds or errs.
            // Do not push timer/HUD (avoids TIME: 9999 / ME 9999 on console).
            if (guidedAwaitingGesture)
                PollGuidedGesture();
            else if (!guidedAwaitingStartButton)
                ReadPokes();
            return;
        }

        timeRemaining -= Time.deltaTime;
        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            EndRound();
            return;
        }

        RefreshHud();
        ReadPokes();

        if (setOpen && flashOpen && Time.time >= flashEndsAt)
            MissFlash();

        if (setOpen && Time.time >= setEndsAt)
            FinishSet(true);
    }

    void ShowObjective()
    {
        if (StoryCutsceneDirector.IsBlockingObjective())
        {
            if (objectiveScreen != null)
                objectiveScreen.SetActive(false);
            return;
        }

        if (objectiveScreen != null)
            objectiveScreen.SetActive(true);
        if (selectHand != null)
            selectHand.SetActive(false);
        if (countdownScreen != null)
            countdownScreen.SetActive(false);

        HideGameplayHud();
        HideWristHud();
    }

    public void ShowHandSelect()
    {
        StartFromObjective();
    }

    public void StartFromObjective()
    {
        if (!StoryCutsceneDirector.CanPressStart())
            return;

        if (ReactionLightGuidedMode.IsActive)
        {
            if (GuidedConsumeStartButtonPress())
                return;

            ReactionLightGuidedLesson lesson = ReactionLightGuidedLesson.Instance;
            if (lesson == null)
                lesson = Object.FindAnyObjectByType<ReactionLightGuidedLesson>();
            if (lesson != null && !lesson.IsRunning && !lesson.IsComplete)
            {
                if (objectiveScreen != null)
                    objectiveScreen.SetActive(false);
                lesson.BeginFromStartButton();
            }
            return;
        }

        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
            return;

        if (running || countingDown)
            return;

        // UI Btn_Start: first press only starts intro (Dialogue circle). Gameplay starts from Btn_Start_World.
        if (ReactionLightIntroDirector.TryConsumeStartButton())
            return;

        // After intro, ignore UI Start — player must poke Btn_Start_World.
    }

    /// <summary>World Btn_Start_World poke — Guided: lesson step / Unguided: countdown.</summary>
    public void StartFromWorldButton()
    {
        if (!StoryCutsceneDirector.CanPressStart())
            return;

        if (ReactionLightGuidedMode.IsActive)
        {
            if (GuidedConsumeStartButtonPress())
                return;

            ReactionLightGuidedLesson lesson = ReactionLightGuidedLesson.Instance;
            if (lesson == null)
                lesson = Object.FindAnyObjectByType<ReactionLightGuidedLesson>();

            // Lesson auto-boots; ignore stray Start presses while teaching.
            if (lesson != null && (lesson.IsRunning || !lesson.IsComplete))
                return;

            return;
        }

        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
            return;
        if (running || countingDown)
            return;
        if (!ReactionLightIntroDirector.IsTrainingUnlocked)
            return;

        StartFromWorldAfterCheck();
    }

    void StartFromWorldAfterCheck()
    {
        if (running || countingDown)
            return;
        // Guided is instructional only — do not start the Unguided 30/45/60/90s Practice Set.
        if (ReactionLightGuidedMode.IsActive)
            return;
        if (!ReactionLightIntroDirector.IsTrainingUnlocked)
            return;

        ProfileManager.TryGetNonDominantLeft(out bool leftHand);
        BeginCountdown(!leftHand);
    }

    public void BeginGuidedLessonShell()
    {
        guidedLessonShell = true;
        guidedAwaitingTutorial = false;
        guidedAwaitingStartButton = false;
        guidedAwaitingGesture = false;
        guidedGestureHeldFor = 0f;
        guidedLastTutorialSuccess = false;
        guidedLastWasMiss = false;
        guidedLastWasDistraction = false;
        ActivePhase = ReactionLightPhaseConfig.ActivePhase;
        phaseSettings = ReactionLightPhaseConfig.Get(ActivePhase);
        ProfileManager.TryGetNonDominantLeft(out bool leftHand);
        useRightHand = !leftHand;
        BindHand();
        greenHits = 0;
        redHits = 0;
        flashMisses = 0;
        hitReactionSum = 0f;
        hitReactionCount = 0;
        flashStartedAt = 0f;
        timeRemaining = 0f;
        setOpen = true;
        flashOpen = false;
        running = true;
        countingDown = false;
        SetBallsVisible(true);
        PlaceBalls();
        AssignColumns();
        PaintAll(LightKind.Red);
        // Guided tutorial: no gameplay timer HUD (was showing TIME: 9999).
        HideGameplayHud();
        HideWristHud();
        SetPressHereVisible(false);
        if (objectiveScreen != null)
            objectiveScreen.SetActive(false);
        if (boardUi == null)
            boardUi = Object.FindFirstObjectByType<ReactionLightBoard>(FindObjectsInactive.Include);
        if (boardUi != null)
            boardUi.ShowReady();
    }

    public Transform GuidedLiveTargetTransform()
    {
        for (int i = 0; i < liveTargets.Count; i++)
        {
            if (liveTargets[i] != null && liveTargets[i].transform != null)
                return liveTargets[i].transform;
        }

        return null;
    }

    public void GuidedSpawnTutorialFlash(ReactionLightGuidedBeat beat)
    {
        if (!guidedLessonShell)
            BeginGuidedLessonShell();

        ClearLiveTargets();
        PaintAll(LightKind.Red);
        if (balls.Count == 0)
        {
            guidedAwaitingTutorial = false;
            guidedLastTutorialSuccess = false;
            return;
        }

        Target ball = PickTutorialBall(beat);
        ReactionLightInputNeed need = beat.need;
        // Green/Blue cues only (red = idle/error). Phase II/III: Green=Grip, Blue=Trigger.
        LightKind paint = need == ReactionLightInputNeed.Grip ? LightKind.Green : LightKind.Blue;
        if (need == ReactionLightInputNeed.Any)
            paint = LightKind.Green;
        // Phase IV teaching: Blue family vs Green family from beat.
        if (phaseSettings.mode == ReactionLightRuleMode.ColorPosition)
            paint = beat.useTriggerFamilyPaint ? LightKind.Blue : LightKind.Green;

        Paint(ball, paint, need, true);
        liveTargets.Add(ball);
        PaintPhase4Distractor(ball);
        flashOpen = true;
        flashStartedAt = Time.time;
        flashEndsAt = float.PositiveInfinity;
        guidedAwaitingTutorial = true;
        guidedLastTutorialSuccess = false;
        guidedLastWasMiss = false;
        guidedLastWasDistraction = false;
        setOpen = true;
        running = true;
        inputFlash = TutorialHudHint(need, beat);
        inputFlashUntil = float.PositiveInfinity;
        ShowTutorialNotes(beat, ball, need);
        RefreshHud();
    }

    static string TutorialHudHint(ReactionLightInputNeed need, ReactionLightGuidedBeat beat)
    {
        string core = ReactionLightPhaseConfig.InputHint(need);
        if (beat.preferLeftColumn)
            return core + " · LEFT";
        if (beat.preferRightColumn)
            return core + " · RIGHT";
        if (need == ReactionLightInputNeed.Any)
            return "POKE · no rush";
        return core + " · no rush";
    }

    void ShowTutorialNotes(ReactionLightGuidedBeat beat, Target active, ReactionLightInputNeed need)
    {
        ClearTutorialNotes();
        if (active == null)
            return;

        AttachTutorialNote(
            active.transform,
            ReactionLightGuidedDialogue.BallNote(need, beat.preferLeftColumn, beat.preferRightColumn),
            new Color(0.2f, 0.95f, 0.45f));

        for (int i = 0; i < liveTargets.Count; i++)
        {
            Target t = liveTargets[i];
            if (t == null || t == active || !t.isDistractor)
                continue;
            AttachTutorialNote(t.transform, ReactionLightGuidedDialogue.DistractorNote, new Color(1f, 0.85f, 0.2f));
        }
    }

    void AttachTutorialNote(Transform ball, string text, Color color)
    {
        if (ball == null || string.IsNullOrEmpty(text))
            return;

        // Lightweight world TMP (no Canvas) — cheaper create/destroy during Guided retries.
        GameObject note = new GameObject("TutorialBallNote");
        note.transform.SetParent(ball, false);
        note.transform.localPosition = new Vector3(0f, 0.16f, 0f);
        note.transform.localRotation = Quaternion.identity;
        note.transform.localScale = Vector3.one * 0.012f;

        TextMeshPro label = note.AddComponent<TextMeshPro>();
        label.text = text;
        label.fontSize = 8f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = color;
        label.fontStyle = FontStyles.Bold;
        label.enableAutoSizing = false;
        label.textWrappingMode = TextWrappingModes.Normal;
        label.raycastTarget = false;
        if (TMP_Settings.defaultFontAsset != null)
            label.font = TMP_Settings.defaultFontAsset;
        if (label.renderer != null)
            label.renderer.sortingOrder = 80;

        note.AddComponent<ReactionLightTutorialNoteBillboard>();
        tutorialNotes.Add(note);
    }

    void ClearTutorialNotes()
    {
        for (int i = 0; i < tutorialNotes.Count; i++)
        {
            if (tutorialNotes[i] != null)
                Destroy(tutorialNotes[i]);
        }
        tutorialNotes.Clear();
    }

    Target PickTutorialBall(ReactionLightGuidedBeat beat)
    {
        if (beat.preferLeftColumn || beat.preferRightColumn)
        {
            for (int i = 0; i < balls.Count; i++)
            {
                Target t = balls[i];
                if (t == null)
                    continue;
                bool left = t.column < Columns / 2;
                if (beat.preferLeftColumn && left)
                    return t;
                if (beat.preferRightColumn && !left)
                    return t;
            }
        }

        return balls[Random.Range(0, balls.Count)];
    }

    public bool GuidedAwaitingTutorialResult => guidedAwaitingTutorial;
    public bool GuidedLastTutorialSuccess => guidedLastTutorialSuccess;
    public bool GuidedLastWasMiss => guidedLastWasMiss;
    public bool GuidedLastWasDistraction => guidedLastWasDistraction;
    public bool GuidedAwaitingStartButton => guidedAwaitingStartButton;
    public bool GuidedAwaitingGesture => guidedAwaitingGesture;

    public void GuidedBeginAwaitGesture(ReactionLightInputNeed need)
    {
        if (!guidedLessonShell)
            BeginGuidedLessonShell();

        guidedAwaitingGesture = true;
        guidedGestureNeed = need;
        guidedGestureHeldFor = 0f;
        ClearLiveTargets();
        PaintAll(LightKind.Red);
        flashOpen = false;
        inputFlash = ReactionLightPhaseConfig.InputHint(need);
        inputFlashUntil = float.PositiveInfinity;
        ShowGestureNote(need);
        RefreshHud();
    }

    void PollGuidedGesture()
    {
        if (!guidedAwaitingGesture)
            return;
        if (grip == null || trigger == null)
            BindHand();

        if (GestureMatches(guidedGestureNeed))
        {
            guidedGestureHeldFor += Time.deltaTime;
            if (guidedGestureHeldFor >= GuidedGestureHoldSeconds)
            {
                guidedAwaitingGesture = false;
                guidedGestureHeldFor = 0f;
                ClearTutorialNotes();
                inputFlash = null;
                inputFlashUntil = 0f;
                ShowWord("Great");
                BallDropSounds.PlayCatch();
                RefreshHud();
            }
        }
        else
        {
            guidedGestureHeldFor = 0f;
        }
    }

    bool GestureMatches(ReactionLightInputNeed need)
    {
        float g = grip != null ? grip.ReadValue<float>() : 0f;
        float t = trigger != null ? trigger.ReadValue<float>() : 0f;
        switch (need)
        {
            case ReactionLightInputNeed.Trigger:
                return t >= Pressed && g < Pressed;
            case ReactionLightInputNeed.Grip:
                return g >= Pressed && t < Pressed;
            default:
                return g >= Pressed || t >= Pressed;
        }
    }

    void ShowGestureNote(ReactionLightInputNeed need)
    {
        ClearTutorialNotes();
        Transform hand = PlayerHands.WritingController(useRightHand);
        if (hand == null)
            return;
        AttachTutorialNote(
            hand,
            ReactionLightGuidedDialogue.GestureNote(need),
            new Color(0.35f, 0.85f, 1f));
    }

    public void GuidedBeginAwaitStartButton(string note)
    {
        if (!guidedLessonShell)
            BeginGuidedLessonShell();

        guidedAwaitingStartButton = true;
        ClearLiveTargets();
        PaintAll(LightKind.Red);
        flashOpen = false;
        inputFlash = "START";
        inputFlashUntil = float.PositiveInfinity;
        // Scene-authored "Press Here!" under StartConveyorButton — no runtime note spam.
        SetPressHereVisible(true);
        RefreshHud();
    }

    public bool GuidedConsumeStartButtonPress()
    {
        if (!guidedAwaitingStartButton)
            return false;

        guidedAwaitingStartButton = false;
        SetPressHereVisible(false);
        ClearTutorialNotes();
        inputFlash = null;
        inputFlashUntil = 0f;
        ShowWord("Great");
        BallDropSounds.PlayCatch();
        RefreshHud();
        return true;
    }

    /// <summary>Scene canvas "Press Here!" under StartConveyorButton (Guided Start step).</summary>
    public void SetPressHereVisible(bool visible)
    {
        Transform pressHere = FindPressHereTransform();
        if (pressHere != null)
            pressHere.gameObject.SetActive(visible);
    }

    static Transform FindPressHereTransform()
    {
        // Prefer under StartConveyorButton (scene hierarchy), then any "Press Here!".
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Transform underConveyor = null;
        Transform any = null;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].name != "Press Here!")
                continue;
            any = all[i];
            if (all[i].parent != null && all[i].parent.name == "StartConveyorButton")
                underConveyor = all[i];
        }
        return underConveyor != null ? underConveyor : any;
    }

    /// <summary>World poke target — prefer Btn_Start_World (Press Here! is only a cue canvas).</summary>
    public static Transform FindStartButtonTransform()
    {
        string[] names = { "Btn_Start_World", "StartConveyorButton" };
        for (int n = 0; n < names.Length; n++)
        {
            GameObject go = GameObject.Find(names[n]);
            if (go != null)
                return go.transform;
        }

        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null)
                continue;
            if (all[i].name == "Btn_Start_World")
                return all[i];
        }

        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == "StartConveyorButton")
                return all[i];
        }
        return null;
    }

    /// <summary>Guided tutorial finished — results + Proceed Simulation. No timed practice.</summary>
    public void EndGuidedLessonShowResults()
    {
        guidedLessonShell = false;
        guidedAwaitingTutorial = false;
        guidedAwaitingStartButton = false;
        guidedAwaitingGesture = false;
        guidedGestureHeldFor = 0f;
        ClearLiveTargets();
        ClearTutorialNotes();
        SetPressHereVisible(false);
        PaintAll(LightKind.Red);
        running = false;
        setOpen = false;
        flashOpen = false;
        countingDown = false;
        SetBallsVisible(false);
        HideGameplayHud();
        HideWristHud();
        HideWord();
        inputFlash = null;
        inputFlashUntil = 0f;
        ShowResults();
    }

    /// <summary>Obsolete path — Guided must not start Simulation play.</summary>
    public void EndGuidedLessonAndStartPractice()
    {
        EndGuidedLessonShowResults();
    }

    public void ChooseLeftHand()
    {
        StartFromObjective();
    }

    public void ChooseRightHand()
    {
        StartFromObjective();
    }

    void BeginCountdown(bool rightHand)
    {
        if (running || countingDown)
            return;
        if (ReactionLightGuidedMode.IsActive)
            return;

        useRightHand = rightHand;
        if (selectHand != null)
            selectHand.SetActive(false);
        if (objectiveScreen != null)
            objectiveScreen.SetActive(false);

        BindHand();
        StartCoroutine(CountdownThenPlay());
    }

    IEnumerator CountdownThenPlay()
    {
        countingDown = true;
        PrepareWorldCountdown();
        if (countdownScreen != null)
            countdownScreen.SetActive(true);

        int[] steps = { 3, 2, 1 };
        for (int i = 0; i < steps.Length; i++)
        {
            if (countdownText != null)
                countdownText.text = steps[i].ToString();

            LevelVoices.PlayCount(steps[i]);
            yield return new WaitForSeconds(1f);
        }

        if (countdownScreen != null)
            countdownScreen.SetActive(false);

        countingDown = false;
        StartRound();
    }

    void PrepareWorldCountdown()
    {
        if (countdownScreen == null)
            countdownScreen = FindNamed("CountdownScreen");
        if (countdownScreen == null)
            return;

        if (countdownText == null)
            countdownText = countdownScreen.GetComponentInChildren<TMP_Text>(true);

        if (countdownText != null)
        {
            RectTransform rect = countdownText.rectTransform;
            rect.localPosition = Vector3.zero;
            rect.localRotation = Quaternion.identity;
            rect.localScale = Vector3.one;
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = new Vector2(50f, 50f);
            countdownText.fontSize = 36f;
            countdownText.alignment = TextAlignmentOptions.Center;
            countdownText.color = Color.white;
        }

        GamePauseMenu.PlaceInFront(countdownScreen);
    }

    void StartRound()
    {
        if (ReactionLightGuidedMode.IsActive)
            return;

        ActivePhase = ReactionLightPhaseConfig.ActivePhase;
        phaseSettings = ReactionLightPhaseConfig.Get(ActivePhase);
        setTotal = Mathf.Max(1, phaseSettings.setCount);

        greenHits = 0;
        redHits = 0;
        hitReactionSum = 0f;
        hitReactionCount = 0;
        flashStartedAt = 0f;
        setsCleared = 0;
        setIndex = 0;
        announcedTier = -1;
        timeRemaining = ReactionLightPhaseConfig.TotalRoundSeconds(phaseSettings);
        roundStartedAt = Time.time;
        setOpen = false;
        flashOpen = false;
        inputFlash = null;
        flashMisses = 0;
        records.Clear();
        running = true;
        touching.Clear();
        LevelVoices.Reset();
        SetBallsVisible(true);
        PlaceBalls();
        AssignColumns();
        ShowGameplayHud();
        ShowWristHud();
        BeginSet();
        RefreshHud();
    }

    void BeginSet()
    {
        if (!running)
            return;

        if (setIndex >= setTotal)
        {
            EndRound();
            return;
        }

        ClearLiveTargets();
        PaintAll(LightKind.Red);

        int skyTier = Mathf.Clamp(ActivePhase - 1, 0, 2);
        if (skyTier != announcedTier)
        {
            announcedTier = skyTier;
            LevelVoices.PlayTier(skyTier);
            BallDropSky.ApplyCurrent(skyTier);
        }

        setStartedAt = Time.time;
        setOpen = true;
        setEndsAt = Time.time + phaseSettings.setDurationSec;
        SpawnFlash();
    }

    void FinishSet(bool cleared)
    {
        if (!running || !setOpen)
            return;

        setEndsAt = float.PositiveInfinity;
        flashEndsAt = float.PositiveInfinity;
        flashOpen = false;
        ClearLiveTargets();
        PaintAll(LightKind.Red);
        RecordSet(cleared);
        if (cleared)
        {
            setsCleared++;
            timeRemaining += SetBonus;
        }

        setIndex++;
        if (setIndex >= setTotal)
        {
            EndRound();
            return;
        }

        BeginSet();
    }

    void SpawnFlash()
    {
        if (!running || !setOpen)
            return;

        ClearLiveTargets();
        PaintAll(LightKind.Red);
        if (balls.Count == 0)
            return;

        Target ball = balls[Random.Range(0, balls.Count)];
        ReactionLightInputNeed need = ResolveNeedFor(ball);
        // Green/Blue cues only (red = idle/error). Phase II/III: Green=Grip, Blue=Trigger.
        LightKind paint = need == ReactionLightInputNeed.Grip ? LightKind.Green : LightKind.Blue;
        if (need == ReactionLightInputNeed.Any)
            paint = LightKind.Green;
        // Phase IV: paint by family (Blue/Green), not by required button alone.
        if (phaseSettings.mode == ReactionLightRuleMode.ColorPosition)
            paint = lastBlueFamily ? LightKind.Blue : LightKind.Green;

        Paint(ball, paint, need, true);
        liveTargets.Add(ball);
        PaintPhase4Distractor(ball);
        flashOpen = true;
        flashStartedAt = Time.time;
        flashEndsAt = Time.time + phaseSettings.flashIntervalSec;
        inputFlash = ReactionLightPhaseConfig.InputHint(need);
        inputFlashUntil = Time.time + Mathf.Min(0.9f, phaseSettings.flashIntervalSec * 0.6f);
        RefreshHud();
    }

    void MissFlash()
    {
        if (!flashOpen)
            return;

        flashOpen = false;
        if (guidedLessonShell)
        {
            guidedAwaitingTutorial = false;
            guidedLastTutorialSuccess = false;
            guidedLastWasMiss = true;
            guidedLastWasDistraction = false;
            ShowWord("Oops");
            BallDropSounds.PlayMiss();
            flashMisses++;
            ClearTutorialNotes();
            ClearLiveTargets();
            PaintAll(LightKind.Red);
            inputFlash = null;
            inputFlashUntil = 0f;
            return;
        }

        flashMisses++;
        ShowWord("Oops");
        BallDropSounds.PlayMiss();
        ClearLiveTargets();
        PaintAll(LightKind.Red);

        if (Time.time >= setEndsAt)
            return;

        SpawnFlash();
    }

    ReactionLightInputNeed ResolveNeedFor(Target ball)
    {
        switch (phaseSettings.mode)
        {
            case ReactionLightRuleMode.TwoColor:
                // Alternate families by random pick.
                return Random.value < 0.5f ? ReactionLightInputNeed.Trigger : ReactionLightInputNeed.Grip;

            case ReactionLightRuleMode.MultiAssign:
                return Random.value < 0.5f ? ReactionLightInputNeed.Trigger : ReactionLightInputNeed.Grip;

            case ReactionLightRuleMode.ColorPosition:
            {
                lastBlueFamily = Random.value < 0.5f;
                bool leftSide = ball.column < Columns / 2;
                return ReactionLightPhaseConfig.ResolveColorPosition(lastBlueFamily, leftSide);
            }

            default:
                return ReactionLightInputNeed.Any;
        }
    }

    void PaintPhase4Distractor(Target active)
    {
        if (phaseSettings.mode != ReactionLightRuleMode.ColorPosition || balls.Count < 2)
            return;

        Target distractor = null;
        for (int i = 0; i < 8; i++)
        {
            Target candidate = balls[Random.Range(0, balls.Count)];
            if (candidate != null && candidate != active)
            {
                distractor = candidate;
                break;
            }
        }

        if (distractor == null)
            return;

        Paint(distractor, LightKind.Yellow, ReactionLightInputNeed.Any, false);
        distractor.isDistractor = true;
        liveTargets.Add(distractor);
    }

    void ClearLiveTargets()
    {
        ClearTutorialNotes();
        for (int i = 0; i < liveTargets.Count; i++)
        {
            if (liveTargets[i] != null)
            {
                liveTargets[i].isLive = false;
                liveTargets[i].isDistractor = false;
                liveTargets[i].required = ReactionLightInputNeed.Any;
            }
        }

        liveTargets.Clear();
        flashOpen = false;
    }

    void AssignColumns()
    {
        if (balls.Count == 0)
            return;

        // Sort by X then assign column buckets.
        List<Target> ordered = new List<Target>(balls);
        ordered.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        for (int i = 0; i < ordered.Count; i++)
            ordered[i].column = Mathf.Clamp(i * Columns / Mathf.Max(1, ordered.Count), 0, Columns - 1);
    }

    void EndRound()
    {
        if (!running)
            return;

        running = false;
        setEndsAt = float.PositiveInfinity;
        RecordSet(false);
        timeLeft = Mathf.Max(0, Mathf.RoundToInt(timeRemaining));
        timeRemaining = timeLeft;
        PaintAll(LightKind.Red);
        touching.Clear();
        SetBallsVisible(false);
        HideGameplayHud();
        HideWristHud();
        HideWord();
        RefreshHud();
        ShowResults();
    }

    void RecordSet(bool cleared)
    {
        if (!setOpen)
            return;

        setOpen = false;
        SetRecord record = new SetRecord();
        record.tier = Mathf.Clamp(setIndex, 0, 2);
        record.cleared = cleared;
        record.reaction = cleared ? Mathf.Max(0f, Time.time - setStartedAt) : 0f;
        records.Add(record);
    }

    void ShowResults()
    {
        // Legacy Guided-only scenes may skip; same-scene Guided shows results + Guidance Summary.
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !ReactionLightGuidedMode.IsActive)
            return;

        GameObject screen = FindNamed("ResultsScreen");
        if (screen == null)
        {
            // ResultsScreen is usually inactive until end — GameObject.Find misses it.
            ReactionLightResults existing = Object.FindFirstObjectByType<ReactionLightResults>(FindObjectsInactive.Include);
            if (existing != null)
                screen = existing.gameObject;
        }

        if (screen == null)
        {
            Transform[] named = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < named.Length; i++)
            {
                if (named[i] != null && named[i].name == "ResultsScreen")
                {
                    screen = named[i].gameObject;
                    break;
                }
            }
        }

        if (screen == null)
            return;

        screen.SetActive(true);
        ReactionLightResults results = screen.GetComponent<ReactionLightResults>();
        if (results == null)
            results = screen.AddComponent<ReactionLightResults>();
        results.Show(BuildReport());
    }

    ReactionLightReport BuildReport()
    {
        int missed = 0;

        for (int i = 0; i < records.Count; i++)
        {
            if (!records[i].cleared)
                missed++;
        }

        int missedTotal = missed + flashMisses;
        int attempts = greenHits + redHits + missedTotal;
        ReactionLightReport report = new ReactionLightReport();
        // Bible: average reaction time of successful taps, not set duration.
        report.averageReactionMs = hitReactionCount == 0 ? 0f : (hitReactionSum / hitReactionCount) * 1000f;
        report.accuracy = attempts == 0 ? 0f : greenHits * 100f / attempts;
        report.correct = greenHits;
        report.incorrect = redHits;
        report.missed = missedTotal;
        return report;
    }

    void NoteCorrectHit()
    {
        greenHits++;
        if (flashStartedAt > 0f)
        {
            hitReactionSum += Mathf.Max(0f, Time.time - flashStartedAt);
            hitReactionCount++;
        }
    }

    string LastSetText()
    {
        if (records.Count == 0)
            return "None";

        SetRecord record = records[records.Count - 1];
        string outcome = record.cleared ? "Cleared" : "Missed";
        return outcome + " · " + TierName(record.tier);
    }

    void ReadPokes()
    {
        if (fingerTip == null)
            BindHand();

        bool poking = fingerTip != null && IsPoking();
        Vector3 tip = poking ? fingerTip.position : Vector3.zero;

        for (int i = 0; i < balls.Count; i++)
        {
            Target ball = balls[i];
            bool hit = poking && Vector3.Distance(tip, ball.transform.position) <= ball.radius + 0.025f;
            if (hit)
            {
                if (touching.Add(ball))
                    Press(ball);
            }
            else
            {
                touching.Remove(ball);
            }
        }
    }

    void Press(Target ball)
    {
        if (!running || !setOpen)
            return;

        if (ball.isDistractor)
        {
            if (guidedLessonShell)
            {
                guidedAwaitingTutorial = false;
                guidedLastTutorialSuccess = false;
                guidedLastWasMiss = false;
                guidedLastWasDistraction = true;
                ShowWord("Wrong");
                BallDropSounds.PlayMiss();
                redHits++;
                flashOpen = false;
                ClearLiveTargets();
                PaintAll(LightKind.Red);
                inputFlash = null;
                inputFlashUntil = 0f;
                return;
            }

            redHits++;
            ShowWord("Wrong");
            BallDropSounds.PlayMiss();
            timeRemaining -= RedPenalty;
            if (timeRemaining <= 0f)
            {
                timeRemaining = 0f;
                EndRound();
            }
            return;
        }

        if (ball.isLive)
        {
            if (!InputMatches(ball.required))
            {
                if (guidedLessonShell)
                {
                    guidedAwaitingTutorial = false;
                    guidedLastTutorialSuccess = false;
                    guidedLastWasMiss = false;
                    ShowWord("Wrong");
                    BallDropSounds.PlayMiss();
                    redHits++;
                    flashOpen = false;
                    ClearLiveTargets();
                    PaintAll(LightKind.Red);
                    inputFlash = null;
                    inputFlashUntil = 0f;
                    return;
                }

                redHits++;
                ShowWord("Wrong");
                BallDropSounds.PlayMiss();
                inputFlash = "NEED " + ReactionLightPhaseConfig.InputHint(ball.required);
                inputFlashUntil = Time.time + 0.85f;
                timeRemaining -= RedPenalty;
                if (timeRemaining <= 0f)
                {
                    timeRemaining = 0f;
                    EndRound();
                }
                return;
            }

            if (guidedLessonShell)
            {
                guidedAwaitingTutorial = false;
                guidedLastTutorialSuccess = true;
                guidedLastWasMiss = false;
                ShowWord("Great");
                BallDropSounds.PlayCatch();
                NoteCorrectHit();
                flashOpen = false;
                flashEndsAt = float.PositiveInfinity;
                ClearLiveTargets();
                PaintAll(LightKind.Red);
                inputFlash = null;
                inputFlashUntil = 0f;
                return;
            }

            NoteCorrectHit();
            ShowWord("Great");
            BallDropSounds.PlayCatch();
            flashOpen = false;
            flashEndsAt = float.PositiveInfinity;
            ClearLiveTargets();
            PaintAll(LightKind.Red);
            if (Time.time < setEndsAt)
                SpawnFlash();
            return;
        }

        // Red (idle / non-target) = error. Guided: count as miss so the step retries.
        if (guidedLessonShell)
        {
            if (!flashOpen || !guidedAwaitingTutorial)
                return;
            guidedAwaitingTutorial = false;
            guidedLastTutorialSuccess = false;
            guidedLastWasMiss = true;
            guidedLastWasDistraction = false;
            ShowWord("Wrong");
            BallDropSounds.PlayMiss();
            flashMisses++;
            flashOpen = false;
            ClearLiveTargets();
            PaintAll(LightKind.Red);
            inputFlash = null;
            inputFlashUntil = 0f;
            return;
        }

        redHits++;
        ShowWord("Wrong");
        BallDropSounds.PlayMiss();
        timeRemaining -= RedPenalty;
        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            EndRound();
        }
    }

    bool InputMatches(ReactionLightInputNeed need)
    {
        float g = grip != null ? grip.ReadValue<float>() : 0f;
        float t = trigger != null ? trigger.ReadValue<float>() : 0f;
        switch (need)
        {
            case ReactionLightInputNeed.Trigger:
                return t >= Pressed;
            case ReactionLightInputNeed.Grip:
                return g >= Pressed;
            default:
                // Phase I: either Grip or Trigger while tip contacts.
                return g >= Pressed || t >= Pressed;
        }
    }

    void BindHand()
    {
        grip?.Dispose();
        trigger?.Dispose();

        string hand = useRightHand ? "{RightHand}" : "{LeftHand}";
        grip = new InputAction(type: InputActionType.Value, binding: "<XRController>" + hand + "/grip");
        trigger = new InputAction(type: InputActionType.Value, binding: "<XRController>" + hand + "/trigger");
        grip.Enable();
        trigger.Enable();
        fingerTip = FindFingerTip();
    }

    bool IsPoking()
    {
        if (grip == null || trigger == null)
            return false;

        float gripAmount = grip.ReadValue<float>();
        float triggerAmount = trigger.ReadValue<float>();
        // Tip contact when either control is pressed (exact need checked in Press).
        return gripAmount >= Pressed || triggerAmount >= Pressed;
    }

    Transform FindFingerTip()
    {
        Transform controller = PlayerHands.WritingController(useRightHand);
        if (controller == null)
            return null;

        Transform tip = null;
        Transform[] children = controller.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            string boneName = children[i].name;
            if (boneName.Contains("index3"))
                tip = children[i];
        }

        return tip;
    }

    void FindBalls()
    {
        balls.Clear();

        // Prefer board slots — avoids scanning every Transform in the scene (Editor TDR hitch).
        ReactionLightBoard board = Object.FindFirstObjectByType<ReactionLightBoard>(FindObjectsInactive.Include);
        if (board != null && board.slots != null)
        {
            for (int i = 0; i < board.slots.Length; i++)
            {
                Transform slot = board.slots[i];
                if (slot == null)
                    continue;
                TryAddBall(slot);
            }
        }

        if (balls.Count > 0)
            return;

        // Fallback: named lookups only (still no full-scene Transform scan).
        TryAddBallByName("Ball");
        for (int i = 1; i <= 11; i++)
            TryAddBallByName("Ball (" + i + ")");
    }

    void TryAddBallByName(string objectName)
    {
        GameObject go = GameObject.Find(objectName);
        if (go == null)
        {
            // Inactive balls: one targeted Resources-style walk via board already preferred.
            return;
        }
        TryAddBall(go.transform);
    }

    void TryAddBall(Transform t)
    {
        if (t == null)
            return;
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i].transform == t)
                return;
        }

        Renderer renderer = t.GetComponent<Renderer>();
        if (renderer == null)
            renderer = t.GetComponentInChildren<Renderer>(true);
        if (renderer == null)
            return;

        Target ball = new Target();
        ball.transform = t;
        ball.renderer = renderer;
        ball.material = renderer.material;
        ball.kind = LightKind.Red;
        ball.radius = t.lossyScale.x * 0.5f;
        balls.Add(ball);
    }

    void PlaceBalls()
    {
        if (balls.Count == 0)
            return;

        // Storyboard console: lights are already seated in the 12-slot board.
        ReactionLightBoard board = FindFirstObjectByType<ReactionLightBoard>();
        if (board != null && board.HasValidSlots())
        {
            for (int i = 0; i < balls.Count; i++)
                balls[i].radius = balls[i].transform.lossyScale.x * 0.5f;
            return;
        }

        Camera headset = Camera.main;
        Vector3 forward = Vector3.forward;
        Vector3 eye = new Vector3(0f, 1.5f, 0f);
        if (headset != null)
        {
            eye = headset.transform.position;
            forward = headset.transform.forward;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.001f)
                forward = Vector3.forward;
            forward.Normalize();
        }

        Vector3 right = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 origin = eye + forward * 0.55f;
        origin.y = eye.y - 0.05f;
        float spacing = 0.2f;

        for (int i = 0; i < balls.Count; i++)
        {
            int column = i % Columns;
            int row = i / Columns;
            if (row >= Rows)
                row = Rows - 1;

            float x = (column - (Columns - 1) * 0.5f) * spacing;
            float y = ((Rows - 1) * 0.5f - row) * spacing;
            balls[i].transform.position = origin + right * x + Vector3.up * y;
            balls[i].radius = balls[i].transform.lossyScale.x * 0.5f;
        }
    }

    void ShowWord(string objectName)
    {
        HideWord();
        CacheWordUi();

        // Prefer console ResultLabel / StatusLabel (visible in cutscene + play).
        if (boardUi != null)
            boardUi.ShowResultFeedback(objectName);
        else
        {
            // Legacy fallback: activate named Great/Wrong/Oops objects.
            GameObject target = null;
            if (objectName == "Great")
                target = wordGreat;
            else if (objectName == "Wrong")
                target = wordWrong;
            else if (objectName == "Oops")
                target = wordOops;
            if (target != null)
                target.SetActive(true);
            else
                SetNamedActive(objectName, true);
        }

        wordHideAt = Time.time + 1.6f;
        if (objectName == "Great")
            SideFeedbackIndicator.ShowCorrect();
        else if (objectName == "Wrong" || objectName == "Oops")
            SideFeedbackIndicator.ShowWrong();
    }

    void HideWordIfDue()
    {
        if (wordHideAt > 0f && Time.time >= wordHideAt)
            HideWord();
    }

    void HideWord()
    {
        wordHideAt = 0f;
        CacheWordUi();
        if (boardUi != null)
            boardUi.ShowReady();

        // Keep legacy word props off so they never flash over the console label.
        if (wordGreat != null)
            wordGreat.SetActive(false);
        if (wordWrong != null)
            wordWrong.SetActive(false);
        if (wordOops != null)
            wordOops.SetActive(false);
    }

    /// <summary>Force ResultLabel back to Ready (intro end / idle).</summary>
    public void ResetResultLabelReady()
    {
        wordHideAt = 0f;
        CacheWordUi();
        if (boardUi != null)
            boardUi.ShowReady();
    }

    void CacheWordUi()
    {
        if (wordUiCached)
            return;
        wordUiCached = true;
        boardUi = Object.FindFirstObjectByType<ReactionLightBoard>(FindObjectsInactive.Include);
        if (boardUi != null)
            boardUi.ResolveResultLabel();
        wordGreat = FindNamed("Great");
        wordWrong = FindNamed("Wrong");
        wordOops = FindNamed("Oops");
        if (wordGreat != null)
            wordGreat.SetActive(false);
        if (wordWrong != null)
            wordWrong.SetActive(false);
        if (wordOops != null)
            wordOops.SetActive(false);
    }

    static void SetNamedActive(string objectName, bool active)
    {
        GameObject go = FindNamed(objectName);
        if (go != null)
            go.SetActive(active);
    }

    static GameObject FindNamed(string objectName)
    {
        // Active-only cheap lookup. Do not scan every Transform (Editor freeze risk).
        return GameObject.Find(objectName);
    }

    void ShowGameplayHud()
    {
        ScreenHudFit hud = FindFirstObjectByType<ScreenHudFit>(FindObjectsInactive.Include);
        if (hud != null)
            hud.ShowGameplay();
    }

    void HideGameplayHud()
    {
        ScreenHudFit hud = FindFirstObjectByType<ScreenHudFit>(FindObjectsInactive.Include);
        if (hud != null)
            hud.HideGameplay();
    }

    void RefreshHudIfChanged()
    {
        string level = !string.IsNullOrEmpty(inputFlash)
            ? inputFlash
            : ReactionLightPhaseConfig.PhaseLabel(ActivePhase) + " · Tutorial";
        if (level == lastHudLevel)
            return;
        lastHudLevel = level;
        RefreshHud();
    }

    void RefreshHud()
    {
        if (guidedLessonShell)
        {
            // Guided: keep console on Ready / Great / Wrong — never write TIME: ####.
            return;
        }

        EnsureHudTexts();

        int seconds = Mathf.Max(0, Mathf.CeilToInt(timeRemaining));
        int shownSet = setIndex + 1;
        if (shownSet > setTotal)
            shownSet = setTotal;
        if (shownSet < 1)
            shownSet = 1;

        string level = !string.IsNullOrEmpty(inputFlash)
            ? inputFlash
            : ReactionLightPhaseConfig.PhaseLabel(ActivePhase) + " · Set " + shownSet;
        lastHudLevel = level;
        SetTexts(levelValues, level);
        SetTexts(timerValues, seconds.ToString());
        SetTexts(setValues, shownSet + "/" + setTotal);

        if (boardUi == null)
            boardUi = FindFirstObjectByType<ReactionLightBoard>();
        if (boardUi != null)
            boardUi.SetTimeSeconds(timeRemaining);
    }

    void EnsureHudTexts()
    {
        if (hudTextsResolved)
            return;
        hudTextsResolved = true;
        FindTexts("Level Value", levelValues);
        FindTexts("Timer Value", timerValues);
        FindTexts("Sets Value", setValues);
    }

    /// <summary>II-D-13: never leave 9999 placeholder copy on the console or HUD.</summary>
    void ClearPlaceholderHud()
    {
        TMP_Text[] labels = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < labels.Length; i++)
        {
            TMP_Text label = labels[i];
            if (label == null || string.IsNullOrEmpty(label.text))
                continue;
            if (label.text.IndexOf("9999", System.StringComparison.Ordinal) < 0)
                continue;

            if (label.gameObject.name == "ResultLabel")
                label.text = "Ready";
            else
                label.text = string.Empty;
        }

        if (boardUi == null)
            boardUi = FindFirstObjectByType<ReactionLightBoard>(FindObjectsInactive.Include);
        if (boardUi != null)
            boardUi.ShowReady();
    }

    void HideWristHud()
    {
        ResolveWristHuds();
        if (leftWristHud != null)
            leftWristHud.SetActive(false);
        if (rightWristHud != null)
            rightWristHud.SetActive(false);
    }

    void ShowWristHud()
    {
        ResolveWristHuds();
        if (leftWristHud != null)
            leftWristHud.SetActive(!useRightHand);
        if (rightWristHud != null)
            rightWristHud.SetActive(useRightHand);
    }

    void ResolveWristHuds()
    {
        if (wristHudsResolved)
            return;
        wristHudsResolved = true;

        // Cheap named lookups only — never scan every Transform in the scene.
        GameObject left = GameObject.Find("Left Hand Canvas");
        if (left == null)
            left = GameObject.Find("Hand Canvas");
        GameObject right = GameObject.Find("Right Hand Canvas");
        if (left != null)
            leftWristHud = left;
        if (right != null)
            rightWristHud = right;
    }

    static bool IsUnder(Transform child, string ancestorName)
    {
        Transform current = child;
        while (current != null)
        {
            if (current.name == ancestorName)
                return true;

            current = current.parent;
        }

        return false;
    }

    static void SetTexts(List<TMP_Text> labels, string value)
    {
        for (int i = 0; i < labels.Count; i++)
        {
            if (labels[i] != null)
                labels[i].text = value;
        }
    }

    static void FindTexts(string objectName, List<TMP_Text> results)
    {
        results.Clear();
        TMP_Text[] labels = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].gameObject.name == objectName)
                results.Add(labels[i]);
        }
    }

    static string TierName(int tier)
    {
        return ReactionLightPhaseConfig.PhaseLabel(tier + 1);
    }

    void SetBallsVisible(bool visible)
    {
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i].transform != null)
                balls[i].transform.gameObject.SetActive(visible);
        }
    }

    void PaintAll(LightKind kind)
    {
        for (int i = 0; i < balls.Count; i++)
            Paint(balls[i], kind);
    }

    static void Paint(Target ball, LightKind kind)
    {
        Paint(ball, kind, ReactionLightInputNeed.Any, false);
    }

    static void Paint(Target ball, LightKind kind, ReactionLightInputNeed need, bool live)
    {
        ball.kind = kind;
        ball.required = need;
        ball.isLive = live;
        ball.isDistractor = kind == LightKind.Yellow;
        if (ball.material == null)
            return;
        Color color = Red;
        if (kind == LightKind.Green)
            color = Green;
        else if (kind == LightKind.Blue)
            color = Blue;
        else if (kind == LightKind.Yellow)
            color = Yellow;

        if (ball.material.HasProperty("_BaseColor"))
            ball.material.SetColor("_BaseColor", color);
        if (ball.material.HasProperty("_Color"))
            ball.material.SetColor("_Color", color);

        ball.material.EnableKeyword("_EMISSION");
        if (ball.material.HasProperty("_EmissionColor"))
            ball.material.SetColor("_EmissionColor", color * 1.4f);
    }

    /// <summary>Intro cutscene: show board, all red idle.</summary>
    public void PrepareBoardForIntro()
    {
        // Do not full-rescan every call — FindObjectsByType on all Transforms can freeze/crash the Editor.
        if (balls.Count == 0 || AnyBallMissing())
            FindBalls();
        SetBallsVisible(true);
        PaintAll(LightKind.Red);
    }

    /// <summary>Story cutscene: show the board with red lights and one green.</summary>
    public void ShowStoryCutsceneBoard()
    {
        PrepareBoardForIntro();
        if (balls.Count == 0)
            return;

        int greenIndex = Mathf.Clamp(balls.Count / 2, 0, balls.Count - 1);
        SetIntroLightGreen(greenIndex, true);
    }

    /// <summary>Hide story-cutscene lights until the round or Guided lesson starts.</summary>
    public void HideStoryCutsceneBoard()
    {
        if (balls.Count == 0 || AnyBallMissing())
            FindBalls();
        PaintAll(LightKind.Red);
        SetBallsVisible(false);
    }

    /// <summary>Cheap intro recolor without rediscovery / visibility churn.</summary>
    public void PaintIntroBoardRed()
    {
        if (balls.Count == 0 || AnyBallMissing())
            FindBalls();
        PaintAll(LightKind.Red);
    }

    bool AnyBallMissing()
    {
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i].transform == null)
                return true;
        }
        return false;
    }

    public Transform GetLightTransform(int index)
    {
        if (balls.Count == 0)
            FindBalls();
        if (index < 0 || index >= balls.Count)
            return balls.Count > 0 ? balls[0].transform : null;
        return balls[index].transform;
    }

    public int IntroLightCount
    {
        get
        {
            if (balls.Count == 0)
                FindBalls();
            return balls.Count;
        }
    }

    public void SetIntroLightGreen(int index, bool green)
    {
        if (balls.Count == 0)
            FindBalls();
        if (index < 0 || index >= balls.Count)
            return;
        Paint(balls[index], green ? LightKind.Green : LightKind.Red);
    }

    /// <summary>Intro cutscene: paint a Blue cue (Phase II–IV). false → Red idle.</summary>
    public void SetIntroLightBlue(int index, bool blue)
    {
        if (balls.Count == 0)
            FindBalls();
        if (index < 0 || index >= balls.Count)
            return;
        Paint(balls[index], blue ? LightKind.Blue : LightKind.Red);
    }

    /// <summary>
    /// Intro helper: index of a ball on the left (preferLeft) or right half of the board by world X.
    /// </summary>
    public int FindIntroLightIndexBySide(bool preferLeft, int fallback = 0)
    {
        if (balls.Count == 0)
            FindBalls();
        if (balls.Count == 0)
            return fallback;

        List<Target> ordered = new List<Target>(balls);
        ordered.Sort((a, b) => a.transform.position.x.CompareTo(b.transform.position.x));
        int mid = ordered.Count / 2;
        Target pick = preferLeft
            ? ordered[Mathf.Clamp(mid / 2, 0, ordered.Count - 1)]
            : ordered[Mathf.Clamp(mid + (ordered.Count - mid) / 2, 0, ordered.Count - 1)];
        for (int i = 0; i < balls.Count; i++)
        {
            if (balls[i] == pick)
                return i;
        }
        return fallback;
    }

    /// <summary>
    /// Intro-only visual feedback matching Press() (Great/Wrong + SFX) without score or timer changes.
    /// </summary>
    public void ShowIntroFeedback(bool success)
    {
        if (success)
        {
            ShowWord("Great");
            BallDropSounds.PlayCatch();
        }
        else
        {
            ShowWord("Wrong");
            BallDropSounds.PlayMiss();
        }
    }

    void FindScreens()
    {
        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (objectiveScreen == null && transforms[i].name == "ObjectiveScreen")
                objectiveScreen = transforms[i].gameObject;
            if (selectHand == null && transforms[i].name == "Select hand")
                selectHand = transforms[i].gameObject;
            if (countdownScreen == null && transforms[i].name == "CountdownScreen")
            {
                countdownScreen = transforms[i].gameObject;
                countdownText = countdownScreen.GetComponentInChildren<TMP_Text>(true);
            }
        }
    }

    void EnsureWorldStartButton()
    {
        ReactionLightStartButton worldStart = GetComponent<ReactionLightStartButton>();
        if (worldStart == null)
            worldStart = gameObject.AddComponent<ReactionLightStartButton>();
        worldStart.Bind(this);
    }

    void WireButtons()
    {
        Wire("Btn_Start", StartFromObjective);
    }

    static void Wire(string objectName, UnityEngine.Events.UnityAction action)
    {
        Button[] buttons = FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject.name != objectName)
                continue;

            buttons[i].onClick.AddListener(action);
        }
    }

}

/// <summary>Keeps Guided tutorial ball notes facing the HMD / main camera.</summary>
public class ReactionLightTutorialNoteBillboard : MonoBehaviour
{
    void LateUpdate()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return;
        Vector3 toCam = cam.transform.position - transform.position;
        if (toCam.sqrMagnitude < 0.0001f)
            return;
        transform.rotation = Quaternion.LookRotation(-toCam.normalized, Vector3.up);
    }
}
