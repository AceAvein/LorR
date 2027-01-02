using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Object Placement unguided round — Phase I–IV on the same scene.
/// Reads ProgressionSessionContext.SelectedPhase for rules, boxes, and timers.
/// </summary>
[DisallowMultipleComponent]
public class ObjectPlacementPhaseIRound : MonoBehaviour
{
    const float ReferenceBeltSpeed = 0.38f;
    const float ReferenceSpawnInterval = 1.6f;
    const float ScoreDelay = 0.18f;
    public const int MaxBeltQueue = 4;
    const float QueueSpacing = 0.17f;

    ObjectPlacementStation station;
    ObjectPlacementConveyorController conveyor;
    Transform yellowBox;
    Transform redBox;
    Transform blueBox;
    Transform greenBox;
    Transform brownBox;
    Collider yellowCol;
    Collider redCol;
    Collider blueCol;
    Collider greenCol;
    Collider brownCol;
    Transform beltStopper;
    Transform catchBox;
    ObjectPlacementSortBox yellowSortBox;
    ObjectPlacementSortBox redSortBox;
    ObjectPlacementSortBox blueSortBox;
    ObjectPlacementSortBox greenSortBox;
    ObjectPlacementSortBox brownSortBox;
    Transform frontDropZone;
    readonly List<ObjectPlacementGroceryItem> beltQueue = new List<ObjectPlacementGroceryItem>();
    readonly List<ObjectPlacementSortBox> activeSortBoxes = new List<ObjectPlacementSortBox>();
    readonly Dictionary<ObjectPlacementSortBox.BoxId, Vector3> boxHomePos = new Dictionary<ObjectPlacementSortBox.BoxId, Vector3>();
    readonly Dictionary<ObjectPlacementSortBox.BoxId, Quaternion> boxHomeRot = new Dictionary<ObjectPlacementSortBox.BoxId, Quaternion>();

    GameObject objectiveScreen;
    GameObject countdownScreen;
    TMP_Text countdownText;
    GameObject resultsScreen;

    readonly List<GameObject> fruitDeck = new List<GameObject>();
    readonly List<GameObject> vegDeck = new List<GameObject>();
    readonly List<GameObject> beverageDeck = new List<GameObject>();
    readonly List<GameObject> fragileDeck = new List<GameObject>();
    readonly List<GameObject> gadgetDeck = new List<GameObject>();
    readonly List<(GameObject template, ObjectPlacementGroceryKind kind)> batchScratch =
        new List<(GameObject, ObjectPlacementGroceryKind)>();
    readonly List<ObjectPlacementGroceryItem> live = new List<ObjectPlacementGroceryItem>();
    readonly List<ObjectPlacementGroceryItem> placed = new List<ObjectPlacementGroceryItem>();
    readonly Queue<SpawnSpec> spawnQueue = new Queue<SpawnSpec>();
    readonly List<ScorePending> scorePending = new List<ScorePending>();

    struct SpawnSpec
    {
        public GameObject template;
        public ObjectPlacementGroceryKind kind;
    }

    struct ScorePending
    {
        public ObjectPlacementGroceryItem item;
        public float at;
    }

    ObjectPlacementPhaseSettings settings;
    int activePhase = 1;

    // Super-Guided lesson shell (one teaching item at a time).
    const float GuidedGestureHoldSeconds = 0.35f;
    const float GuidedGesturePressed = 0.4f;
    bool guidedLessonShell;
    bool guidedTutorialItemLive;
    bool guidedLastTutorialCorrect;
    bool guidedAwaitingStartButton;
    bool guidedAwaitingGesture;
    bool guidedAwaitingBoxDelivery;
    ReactionLightInputNeed guidedGestureNeed;
    float guidedGestureHeldFor;
    readonly List<GameObject> tutorialNotes = new List<GameObject>();
    bool countingDown;
    bool running;
    bool setOpen;
    bool boxDeliveryPhase;
    bool waitingForConveyorStart;
    bool timeExpired;
    int setIndex;
    int setCorrect;
    int setWrong;
    int placedTotal;
    int placedCorrect;
    int boxesDelivered;
    int resolvedSinceSwap;
    float spawnTimer;
    float wrongControlFlashUntil;
    float roundStartedAt;
    float setStartedAt;
    float timeLimitSec;

    public bool BeltIsRunning => conveyor != null && conveyor.IsRunning;
    public float BeltFlowSpeed => conveyor != null ? conveyor.BeltFlowSpeed : 0.10f;

    /// <summary>Unguided belt keeps moving. Guided may still pause a full teaching queue.</summary>
    public bool ItemBeltMotionPaused =>
        !UseCatchFlow && (!BeltQueueHasRoom || CountItemsOnBelt() >= MaxBeltQueue);

    public bool UseCatchFlow =>
        !guidedLessonShell && !ObjectPlacementGuidedMode.IsActive;

    /// <summary>Legacy alias for ItemBeltMotionPaused.</summary>
    public bool LeftBeltMotionPaused => ItemBeltMotionPaused;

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
        // Guided Object Placement uses the same Color Sort scene (SelectedMode = Guided).
        if (!scene.IsValid() || !ModuleScenes.IsColorSort(scene.name))
            return;

        if (Object.FindAnyObjectByType<ObjectPlacementStation>() == null)
            return;

        if (Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>() != null)
            return;

        ColorSortRound legacy = Object.FindAnyObjectByType<ColorSortRound>();
        if (legacy != null)
            Object.Destroy(legacy.gameObject);

        GameObject host = new GameObject("ObjectPlacementPhaseIRound");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ObjectPlacementPhaseIRound>();
    }

    void Awake()
    {
        station = Object.FindAnyObjectByType<ObjectPlacementStation>();
        if (station == null)
        {
            enabled = false;
            return;
        }

        conveyor = station.GetComponent<ObjectPlacementConveyorController>();
        activePhase = ObjectPlacementPhaseConfig.ActivePhase;
        settings = ObjectPlacementPhaseConfig.Get(activePhase);
        ObjectPlacementControllerInput.EnsureBound();
        CacheBoxes();
        ApplyPhaseBoxVisibility();
        CacheStopper();
        EnsureCatchBox();
        SetupSortBoxes();
        StripLegacyProps();
        ObjectPlacementItemLibrary.EnsureLoaded();

        objectiveScreen = FindNamed("ObjectiveScreen");
        resultsScreen = FindNamed("ResultsScreen");
        if (resultsScreen != null)
            resultsScreen.SetActive(false);

        EnsureCountdown();
        WireStart();
        ObjectPlacementFarGrabBlocker.Install();
        if (ObjectPlacementGuidedMode.IsActive)
        {
            if (objectiveScreen != null)
                objectiveScreen.SetActive(false);
            HideResultsScreen();
            SetPressHereVisible(false);
            station.SetScreenText("GUIDED");
        }
        else
        {
            ShowObjective();
            station.SetScreenText("PHASE " + ToRoman(activePhase));
        }

        RefreshPhaseHud();
    }

    void RefreshPhaseHud()
    {
        string label = ObjectPlacementPhaseConfig.PhaseLabel(activePhase);
        TMP_Text[] labels = Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i] != null && labels[i].gameObject.name == "Level Value")
                labels[i].text = label;
        }
    }

    void Update()
    {
        if (GamePauseMenu.IsFrozen)
            return;

        TickScorePending();

        if (guidedLessonShell && guidedAwaitingGesture)
            PollGuidedGesture();

        if (!running || !setOpen)
            return;

        if (!BeltIsRunning)
        {
            waitingForConveyorStart = true;
            if (Time.time > wrongControlFlashUntil && !guidedLessonShell)
                station.SetScreenText("PRESS START");
            return;
        }

        if (waitingForConveyorStart)
        {
            waitingForConveyorStart = false;
            if (!guidedLessonShell)
                RefreshSetHud();
        }

        // Guided teaching items are untimed; free practice uses phase timers.
        if (!guidedLessonShell && settings.timeLimited && !timeExpired)
        {
            float left = timeLimitSec - (Time.time - setStartedAt);
            if (left <= 0f)
            {
                timeExpired = true;
                station.SetScreenText("TIME UP");
                FinishSet();
                return;
            }

            if (Time.time > wrongControlFlashUntil && (Time.frameCount % 15) == 0)
                station.SetScreenText("SET " + (setIndex + 1) + "  " + Mathf.CeilToInt(left) + "s");
        }

        // Keep item belt speed locked to FlowMarks (only while conveyor is on).
        float speed = BeltFlowSpeed;
        for (int i = 0; i < live.Count; i++)
        {
            if (live[i] != null && !live[i].Resolved)
                live[i].SetBeltSpeed(speed);
        }

        TickSpawn();
    }

    void CacheBoxes()
    {
        if (station.boxesRoot != null)
        {
            yellowBox = station.boxesRoot.Find("Yellow Box");
            redBox = station.boxesRoot.Find("Red Box");
            blueBox = station.boxesRoot.Find("Blue Box");
            greenBox = station.boxesRoot.Find("Green Box");
            brownBox = station.boxesRoot.Find("Brown Box");
        }

        if (yellowBox == null)
            yellowBox = station.yellowBox;
        if (redBox == null)
            redBox = station.redBox;
        if (blueBox == null)
            blueBox = station.blueBox;
        if (greenBox == null)
            greenBox = station.greenBox;
        if (brownBox == null)
            brownBox = station.brownBox;

        yellowBox = ResolveNamedBox(yellowBox, "Yellow Box");
        redBox = ResolveNamedBox(redBox, "Red Box");
        blueBox = ResolveNamedBox(blueBox, "Blue Box");
        greenBox = ResolveNamedBox(greenBox, "Green Box");
        brownBox = ResolveNamedBox(brownBox, "Brown Box");

        yellowCol = EnsureTriggerCollider(yellowBox);
        redCol = EnsureTriggerCollider(redBox);
        blueCol = EnsureTriggerCollider(blueBox);
        greenCol = EnsureTriggerCollider(greenBox);
        brownCol = EnsureTriggerCollider(brownBox);

        if (station.boxesRoot != null)
            station.boxesRoot.gameObject.SetActive(true);

        CacheBoxHomes();
    }

    static Transform ResolveNamedBox(Transform current, string objectName)
    {
        if (current != null)
            return current;
        GameObject go = FindNamed(objectName);
        return go != null ? go.transform : null;
    }

    void CacheBoxHomes()
    {
        boxHomePos.Clear();
        boxHomeRot.Clear();
        RememberHome(ObjectPlacementSortBox.BoxId.Yellow, yellowBox);
        RememberHome(ObjectPlacementSortBox.BoxId.Red, redBox);
        RememberHome(ObjectPlacementSortBox.BoxId.Blue, blueBox);
        RememberHome(ObjectPlacementSortBox.BoxId.Green, greenBox);
        RememberHome(ObjectPlacementSortBox.BoxId.Brown, brownBox);
    }

    void RememberHome(ObjectPlacementSortBox.BoxId id, Transform box)
    {
        if (box == null)
            return;
        boxHomePos[id] = box.position;
        boxHomeRot[id] = box.rotation;
    }

    void SetupSortBoxes()
    {
        EnsureFrontDropZone();
        yellowSortBox = ConfigureSortBox(yellowBox, ObjectPlacementSortBox.BoxId.Yellow);
        redSortBox = ConfigureSortBox(redBox, ObjectPlacementSortBox.BoxId.Red);
        blueSortBox = ConfigureSortBox(blueBox, ObjectPlacementSortBox.BoxId.Blue);
        greenSortBox = ConfigureSortBox(greenBox, ObjectPlacementSortBox.BoxId.Green);
        brownSortBox = ConfigureSortBox(brownBox, ObjectPlacementSortBox.BoxId.Brown);
        RebuildActiveSortBoxes();
        SetSortBoxesGrabEnabled(false);
    }

    void RebuildActiveSortBoxes()
    {
        activeSortBoxes.Clear();
        if (KindEnabled(ObjectPlacementGroceryKind.Fruit) && yellowSortBox != null)
            activeSortBoxes.Add(yellowSortBox);
        if (KindEnabled(ObjectPlacementGroceryKind.Vegetable) && redSortBox != null)
            activeSortBoxes.Add(redSortBox);
        if (KindEnabled(ObjectPlacementGroceryKind.Beverage) && blueSortBox != null)
            activeSortBoxes.Add(blueSortBox);
        if (KindEnabled(ObjectPlacementGroceryKind.Fragile) && greenSortBox != null)
            activeSortBoxes.Add(greenSortBox);
        if (KindEnabled(ObjectPlacementGroceryKind.Gadget) && brownSortBox != null)
            activeSortBoxes.Add(brownSortBox);
    }

    bool KindEnabled(ObjectPlacementGroceryKind kind)
    {
        if (settings.kinds == null)
            return false;
        for (int i = 0; i < settings.kinds.Length; i++)
        {
            if (settings.kinds[i] == kind)
                return true;
        }
        return false;
    }

    ObjectPlacementSortBox ConfigureSortBox(Transform box, ObjectPlacementSortBox.BoxId id)
    {
        if (box == null)
            return null;

        ObjectPlacementSortBox sort = box.GetComponent<ObjectPlacementSortBox>();
        if (sort == null)
            sort = box.gameObject.AddComponent<ObjectPlacementSortBox>();

        Transform belt;
        float dir;
        GetBoxConveyor(out belt, out dir);
        sort.Configure(this, id, belt, frontDropZone, dir);
        return sort;
    }

    /// <summary>Front belt carries grocery items. Both belts flow toward the left.</summary>
    void GetItemConveyor(out Transform belt, out float direction)
    {
        belt = station.beltSurface != null ? station.beltSurface : station.conveyor;
        direction = -1f;
    }

    /// <summary>Left belt carries sorted boxes into the ExitTunnel / supply.</summary>
    void GetBoxConveyor(out Transform belt, out float direction)
    {
        belt = station.beltSurfaceLeft != null ? station.beltSurfaceLeft : station.conveyorLeft;
        if (belt == null)
            belt = station.beltSurface != null ? station.beltSurface : station.conveyor;
        // Default: into conveyor / toward tunnel along -belt.right.
        direction = -1f;

        Transform tunnel = station.supplyBoxLeft;
        if (tunnel == null && station.conveyorLeft != null)
            tunnel = station.conveyorLeft.Find("ExitTunnel");

        if (belt != null && tunnel != null)
        {
            Vector3 toTunnel = tunnel.position - belt.position;
            // Toward tunnel so dropped boxes ride into the conveyor exit.
            direction = Vector3.Dot(toTunnel, belt.right) >= 0f ? 1f : -1f;
        }
    }

    void EnsureFrontDropZone()
    {
        Transform belt;
        float dir;
        GetBoxConveyor(out belt, out dir);
        if (belt == null)
            return;

        Transform existing = belt.Find("BoxDropZone");
        if (existing == null && belt.parent != null)
            existing = belt.parent.Find("BoxDropZone");

        if (existing != null)
        {
            frontDropZone = existing;
            return;
        }

        GameObject zone = new GameObject("BoxDropZone");
        Transform parent = belt.parent != null ? belt.parent : belt;
        zone.transform.SetParent(parent, false);

        // Sit above the open run of the left (box) belt so crates are easy to land.
        Vector3 local = belt.localPosition + new Vector3(0f, 0.18f, 0f);
        if (belt.parent == parent)
            zone.transform.localPosition = local;
        else
            zone.transform.position = belt.position + Vector3.up * 0.18f;

        zone.transform.localRotation = Quaternion.identity;
        BoxCollider col = zone.AddComponent<BoxCollider>();
        col.isTrigger = true;
        float len = Mathf.Max(1.0f, Mathf.Abs(belt.lossyScale.x) * 1.1f);
        float depth = Mathf.Max(0.45f, Mathf.Abs(belt.lossyScale.z) * 1.4f);
        col.size = new Vector3(len, 0.45f, depth);
        col.center = Vector3.zero;
        frontDropZone = zone.transform;
    }

    void SetSortBoxesGrabEnabled(bool enabled)
    {
        for (int i = 0; i < activeSortBoxes.Count; i++)
        {
            if (activeSortBoxes[i] != null)
                activeSortBoxes[i].SetGrabEnabled(enabled);
        }

        // Scoring volumes stay triggers while sorting; grab mode flips collider in SortBox.
        if (!enabled)
        {
            if (yellowCol != null) yellowCol.isTrigger = true;
            if (redCol != null) redCol.isTrigger = true;
            if (blueCol != null) blueCol.isTrigger = true;
            if (greenCol != null) greenCol.isTrigger = true;
            if (brownCol != null) brownCol.isTrigger = true;
        }
    }

    void ApplyPhaseBoxVisibility()
    {
        SetBoxActive(yellowBox, KindEnabled(ObjectPlacementGroceryKind.Fruit));
        SetBoxActive(redBox, KindEnabled(ObjectPlacementGroceryKind.Vegetable));
        SetBoxActive(blueBox, KindEnabled(ObjectPlacementGroceryKind.Beverage));
        SetBoxActive(greenBox, KindEnabled(ObjectPlacementGroceryKind.Fragile));
        SetBoxActive(brownBox, KindEnabled(ObjectPlacementGroceryKind.Gadget));
    }

    static void SetBoxActive(Transform box, bool active)
    {
        if (box != null)
            box.gameObject.SetActive(active);
    }

    static Collider EnsureTriggerCollider(Transform box)
    {
        if (box == null)
            return null;

        Collider col = box.GetComponent<Collider>();
        if (col == null)
            col = box.gameObject.AddComponent<BoxCollider>();
        col.isTrigger = true;
        return col;
    }

    void CacheStopper()
    {
        Transform belt;
        float dir;
        GetItemConveyor(out belt, out dir);
        beltStopper = station.EnsureItemStopper(dir);
        station.EnsureItemSpawn(dir);
    }

    void StripLegacyProps()
    {
        GameObject shapes = FindNamed("Shapes");
        if (shapes != null && (station == null || !shapes.transform.IsChildOf(station.transform)))
            shapes.SetActive(false);

        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t.name != "Boxes")
                continue;
            if (station != null && t.IsChildOf(station.transform))
                continue;
            if (t.parent == null)
                t.gameObject.SetActive(false);
        }
    }

    void WireStart()
    {
        Button[] buttons = Object.FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i].gameObject.name != "Btn_Start")
                continue;
            buttons[i].onClick.RemoveListener(OnStartPressed);
            buttons[i].onClick.AddListener(OnStartPressed);
        }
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
    }

    void OnStartPressed()
    {
        if (!StoryCutsceneDirector.CanPressStart())
            return;

        // Guided: Objective Start begins the lesson after the story cutscene.
        if (ObjectPlacementGuidedMode.IsActive)
        {
            if (GuidedConsumeStartButtonPress())
                return;

            ObjectPlacementGuidedLesson lesson = ObjectPlacementGuidedLesson.Instance;
            if (lesson == null)
                lesson = Object.FindAnyObjectByType<ObjectPlacementGuidedLesson>();

            if (lesson != null && !lesson.IsRunning && !lesson.IsComplete)
                lesson.BeginFromStartButton();
            return;
        }

        if (countingDown || running)
            return;

        // Unguided: intro director owns the first Btn_Start (walk → dialogue).
        if (!ObjectPlacementIntroDirector.HasCompleted)
        {
            ObjectPlacementIntroDirector.TryConsumeStartButton();
            return;
        }

        if (objectiveScreen != null)
            objectiveScreen.SetActive(false);

        StartCoroutine(CountdownThenStart());
    }

    /// <summary>Prepare boxes/station for Guided teaching without starting the timed practice set.</summary>
    public void BeginGuidedLessonShell()
    {
        guidedLessonShell = true;
        guidedTutorialItemLive = false;
        guidedLastTutorialCorrect = false;
        guidedAwaitingStartButton = false;
        guidedAwaitingGesture = false;
        guidedAwaitingBoxDelivery = false;
        guidedGestureHeldFor = 0f;
        ClearTutorialNotes();
        SetPressHereVisible(false);
        HideResultsScreen();
        activePhase = ObjectPlacementPhaseConfig.ActivePhase;
        settings = ObjectPlacementPhaseConfig.Get(activePhase);
        ApplyPhaseBoxVisibility();
        RebuildActiveSortBoxes();
        RestoreBoxHomes();
        ClearPlacedInBoxes();
        ClearUnresolvedLive();
        beltQueue.Clear();
        spawnQueue.Clear();
        scorePending.Clear();
        RefillDecks();
        setIndex = 0;
        placedTotal = 0;
        placedCorrect = 0;
        setCorrect = 0;
        setWrong = 0;
        resolvedSinceSwap = 0;
        boxDeliveryPhase = false;
        timeExpired = false;
        roundStartedAt = Time.time;
        running = true;
        setOpen = true;
        SetSortBoxesGrabEnabled(false);
        waitingForConveyorStart = !BeltIsRunning;
        if (station != null)
            station.SetScreenText("GUIDED");
    }

    public void HideResultsScreen()
    {
        if (resultsScreen == null)
            resultsScreen = FindNamed("ResultsScreen");
        if (resultsScreen != null)
            resultsScreen.SetActive(false);
    }

    public bool GuidedAwaitingStartButton => guidedAwaitingStartButton;
    public bool GuidedAwaitingGesture => guidedAwaitingGesture;
    public bool GuidedAwaitingBoxDelivery => guidedAwaitingBoxDelivery;

    /// <summary>Guided: enable two-hand crate grabs onto left conveyor (no EndRound).</summary>
    public void GuidedBeginAwaitBoxDelivery()
    {
        if (!guidedLessonShell)
            BeginGuidedLessonShell();

        guidedAwaitingBoxDelivery = true;
        boxesDelivered = 0;
        boxDeliveryPhase = true;
        ScoreUnresolvedAssignedAsMisses();
        ClearUnresolvedLive();
        spawnQueue.Clear();
        RebuildActiveSortBoxes();
        for (int i = 0; i < activeSortBoxes.Count; i++)
        {
            if (activeSortBoxes[i] != null)
                activeSortBoxes[i].ResetToHomeForGuided();
        }

        SetSortBoxesGrabEnabled(true);
        if (conveyor != null)
            conveyor.SetLeftBeltActive(false);
        if (station != null)
            station.SetScreenText("BOTH HANDS → LEFT CONVEYOR");
    }

    void GuidedFinishBoxDelivery()
    {
        guidedAwaitingBoxDelivery = false;
        boxDeliveryPhase = false;
        SetSortBoxesGrabEnabled(false);
        if (conveyor != null)
            conveyor.StopConveyors();
        for (int i = 0; i < activeSortBoxes.Count; i++)
        {
            if (activeSortBoxes[i] != null)
                activeSortBoxes[i].ResetToHomeForGuided();
        }

        RestoreBoxHomes();
        if (station != null)
            station.SetScreenText("GUIDED");
    }

    public void GuidedBeginAwaitGesture(ReactionLightInputNeed need)
    {
        if (!guidedLessonShell)
            BeginGuidedLessonShell();

        guidedAwaitingGesture = true;
        guidedGestureNeed = need;
        guidedGestureHeldFor = 0f;
        ShowGestureNote(need);
    }

    void PollGuidedGesture()
    {
        if (!guidedAwaitingGesture)
            return;

        // Grip/Trigger pressed is enough; accept either hand (Trigger may ride with Grip).
        if (GestureMatches(guidedGestureNeed, true) || GestureMatches(guidedGestureNeed, false))
        {
            guidedGestureHeldFor += Time.deltaTime;
            if (guidedGestureHeldFor >= GuidedGestureHoldSeconds)
            {
                guidedAwaitingGesture = false;
                guidedGestureHeldFor = 0f;
                ClearTutorialNotes();
                BallDropSounds.PlayCatch();
            }
        }
        else
        {
            guidedGestureHeldFor = 0f;
        }
    }

    static bool GestureMatches(ReactionLightInputNeed need, bool leftHand)
    {
        float g = ObjectPlacementControllerInput.ReadGrip(leftHand);
        float t = ObjectPlacementControllerInput.ReadTrigger(leftHand);
        switch (need)
        {
            case ReactionLightInputNeed.Trigger:
                return t >= GuidedGesturePressed;
            case ReactionLightInputNeed.Grip:
                return g >= GuidedGesturePressed;
            default:
                return g >= GuidedGesturePressed || t >= GuidedGesturePressed;
        }
    }

    void ShowGestureNote(ReactionLightInputNeed need)
    {
        ClearTutorialNotes();
        bool ndhLeft = ProfileManager.IsNonDominantLeft();
        Transform hand = PlayerHands.WritingController(!ndhLeft);
        if (hand == null)
            return;
        AttachTutorialNote(hand, ObjectPlacementGuidedDialogue.GestureNote(need), new Color(0.35f, 0.85f, 1f));
    }

    void AttachTutorialNote(Transform anchor, string text, Color color)
    {
        if (anchor == null || string.IsNullOrEmpty(text))
            return;

        GameObject note = new GameObject("TutorialOpNote");
        note.transform.SetParent(anchor, false);
        note.transform.localPosition = new Vector3(0f, 0.12f, 0f);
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

    public void GuidedBeginAwaitStartButton()
    {
        if (!guidedLessonShell)
            BeginGuidedLessonShell();

        guidedAwaitingStartButton = true;
        SetPressHereVisible(true);
        if (station != null)
            station.SetScreenText("PRESS START");
    }

    public bool GuidedConsumeStartButtonPress()
    {
        if (!guidedAwaitingStartButton)
            return false;

        guidedAwaitingStartButton = false;
        SetPressHereVisible(false);
        ClearTutorialNotes();
        GuidedEnsureConveyorRunning();
        BallDropSounds.PlayCatch();
        if (station != null)
            station.SetScreenText("GUIDED");
        return true;
    }

    /// <summary>Scene "Press Here!" near Btn_Start_World (Guided Start step).</summary>
    public void SetPressHereVisible(bool visible)
    {
        Transform pressHere = FindPressHereTransform();
        if (pressHere != null)
            pressHere.gameObject.SetActive(visible);
    }

    static Transform FindPressHereTransform()
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        Transform underStart = null;
        Transform any = null;
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].name != "Press Here!")
                continue;
            any = all[i];
            Transform parent = all[i].parent;
            if (parent != null &&
                (parent.name == "StartConveyorButton" ||
                 parent.name.Contains("Start") ||
                 parent.name.Contains("Btn_Start")))
                underStart = all[i];
        }
        return underStart != null ? underStart : any;
    }

    /// <summary>Start front belt for Guided tutorial spawns (no countdown / practice).</summary>
    public void GuidedEnsureConveyorRunning()
    {
        if (conveyor == null && station != null)
            conveyor = station.GetComponent<ObjectPlacementConveyorController>();
        if (conveyor != null && !conveyor.IsRunning)
            conveyor.StartConveyors();
        waitingForConveyorStart = false;
    }

    /// <summary>Guided tutorial finished — Results + Proceed Simulation. No timed practice.</summary>
    public void EndGuidedLessonShowResults()
    {
        guidedLessonShell = false;
        guidedTutorialItemLive = false;
        guidedAwaitingStartButton = false;
        guidedAwaitingGesture = false;
        if (guidedAwaitingBoxDelivery)
            GuidedFinishBoxDelivery();
        guidedAwaitingBoxDelivery = false;
        guidedGestureHeldFor = 0f;
        ClearTutorialNotes();
        SetPressHereVisible(false);
        ScoreUnresolvedAssignedAsMisses();
        ClearUnresolvedLive();
        spawnQueue.Clear();
        running = false;
        setOpen = false;
        boxDeliveryPhase = false;
        SetSortBoxesGrabEnabled(false);
        if (conveyor != null)
            conveyor.StopConveyors();
        if (station != null)
            station.SetScreenText("DONE");

        if (resultsScreen == null)
            resultsScreen = FindNamed("ResultsScreen");
        if (resultsScreen == null)
            return;

        resultsScreen.SetActive(true);
        ColorSortResults results = resultsScreen.GetComponent<ColorSortResults>();
        if (results == null)
            results = resultsScreen.AddComponent<ColorSortResults>();

        ColorSortReport report = new ColorSortReport();
        report.accuracy = placedTotal > 0 ? (100f * placedCorrect / placedTotal) : 0f;
        report.completionTime = Mathf.Max(0, Mathf.RoundToInt(Time.time - roundStartedAt));
        report.correct = placedCorrect;
        report.incorrect = Mathf.Max(0, placedTotal - placedCorrect);
        results.Show(report);
    }

    public void GuidedSpawnTutorialItem(ObjectPlacementGroceryKind kind)
    {
        if (!guidedLessonShell)
            BeginGuidedLessonShell();

        ScoreUnresolvedAssignedAsMisses();
        ClearUnresolvedLive();
        beltQueue.Clear();
        spawnQueue.Clear();
        scorePending.Clear();
        guidedTutorialItemLive = true;
        guidedLastTutorialCorrect = false;
        setOpen = true;
        running = true;

        GameObject template = TakeTemplateForKind(kind);
        if (template == null)
        {
            guidedTutorialItemLive = false;
            Debug.LogWarning("[ObjectPlacement] Guided tutorial missing template for " + kind);
            return;
        }

        spawnQueue.Enqueue(new SpawnSpec { template = template, kind = kind });
        spawnTimer = 0.05f;
        // If conveyor already running, TickSpawn will release immediately.
        if (BeltIsRunning)
            TickSpawn();
    }

    public bool GuidedHasUnresolvedTutorialItem => guidedLessonShell && guidedTutorialItemLive;

    public bool GuidedLastTutorialCorrect => guidedLastTutorialCorrect;

    public Transform GuidedLiveItemTransform()
    {
        for (int i = 0; i < live.Count; i++)
        {
            if (live[i] != null)
                return live[i].transform;
        }

        return null;
    }

    public Transform GuidedBoxForKind(ObjectPlacementGroceryKind kind)
    {
        return BoxTransform(ObjectPlacementPhaseConfig.BoxForKind(kind));
    }

    public Transform GuidedDeliveryBox(int index)
    {
        if (index == 0)
            return yellowBox;
        if (index == 1)
            return redBox;
        return null;
    }

    /// <summary>Obsolete path — Guided must not start Simulation play.</summary>
    public void EndGuidedLessonAndStartPractice()
    {
        EndGuidedLessonShowResults();
    }

    /// <summary>Called after Rivera intro cutscene — arm training without another countdown.</summary>
    public void ArmTrainingAfterIntro()
    {
        if (running || countingDown)
            return;

        if (objectiveScreen != null)
            objectiveScreen.SetActive(false);

        StartRound();
    }

    public int ActivePhase => activePhase;

    IEnumerator CountdownThenStart()
    {
        countingDown = true;
        EnsureCountdown();
        GamePauseMenu.PlaceInFront(countdownScreen);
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

    void StartRound()
    {
        activePhase = ObjectPlacementPhaseConfig.ActivePhase;
        settings = ObjectPlacementPhaseConfig.Get(activePhase);
        ApplyPhaseBoxVisibility();
        RebuildActiveSortBoxes();
        RestoreBoxHomes();

        setIndex = 0;
        placedTotal = 0;
        placedCorrect = 0;
        boxesDelivered = 0;
        resolvedSinceSwap = 0;
        boxDeliveryPhase = false;
        timeExpired = false;
        roundStartedAt = Time.time;
        running = true;
        ClearPlacedInBoxes();
        RefillDecks();
        SetSortBoxesGrabEnabled(false);
        if (ObjectPlacementGuidedMode.IsActive && ObjectPlacementGuidedCoach.Instance != null)
            ObjectPlacementGuidedCoach.Instance.OnPracticeStarted();
        BeginSet();
        // Conveyor starts only from Btn_Start_World poke — not from UI start.
        waitingForConveyorStart = !BeltIsRunning;
        if (waitingForConveyorStart)
            station.SetScreenText("PRESS START");
    }

    void RefillDecks()
    {
        fruitDeck.Clear();
        vegDeck.Clear();
        beverageDeck.Clear();
        fragileDeck.Clear();
        gadgetDeck.Clear();
        fruitDeck.AddRange(ObjectPlacementItemLibrary.Fruits);
        vegDeck.AddRange(ObjectPlacementItemLibrary.Vegetables);
        beverageDeck.AddRange(ObjectPlacementItemLibrary.Beverages);
        fragileDeck.AddRange(ObjectPlacementItemLibrary.Fragile);
        gadgetDeck.AddRange(ObjectPlacementItemLibrary.Gadgets);
        Shuffle(fruitDeck);
        Shuffle(vegDeck);
        Shuffle(beverageDeck);
        Shuffle(fragileDeck);
        Shuffle(gadgetDeck);
    }

    void BeginSet()
    {
        ClearUnresolvedLive();
        // Keep sorted items in boxes across sets (clear only on new round).
        beltQueue.Clear();
        spawnQueue.Clear();
        scorePending.Clear();
        setCorrect = 0;
        setWrong = 0;
        resolvedSinceSwap = 0;
        spawnTimer = 0.35f;
        setOpen = true;
        boxDeliveryPhase = false;
        timeExpired = false;
        setStartedAt = Time.time;
        timeLimitSec = settings.timeLimitSec;
        SetSortBoxesGrabEnabled(false);

        ObjectPlacementPhaseConfig.BuildBalancedBatch(settings, TakeTemplateForKind, batchScratch);
        Shuffle(batchScratch);
        for (int i = 0; i < batchScratch.Count; i++)
        {
            if (batchScratch[i].template != null)
            {
                spawnQueue.Enqueue(new SpawnSpec
                {
                    template = batchScratch[i].template,
                    kind = batchScratch[i].kind
                });
            }
        }

        RefreshSetHud();
    }

    GameObject TakeTemplateForKind(ObjectPlacementGroceryKind kind)
    {
        switch (kind)
        {
            case ObjectPlacementGroceryKind.Fruit:
                return TakeNext(fruitDeck, ObjectPlacementItemLibrary.Fruits);
            case ObjectPlacementGroceryKind.Vegetable:
                return TakeNext(vegDeck, ObjectPlacementItemLibrary.Vegetables);
            case ObjectPlacementGroceryKind.Beverage:
                return TakeNext(beverageDeck, ObjectPlacementItemLibrary.Beverages);
            case ObjectPlacementGroceryKind.Fragile:
                return TakeNext(fragileDeck, ObjectPlacementItemLibrary.Fragile);
            case ObjectPlacementGroceryKind.Gadget:
                return TakeNext(gadgetDeck, ObjectPlacementItemLibrary.Gadgets);
            default:
                return TakeNext(fruitDeck, ObjectPlacementItemLibrary.Fruits);
        }
    }

    void RefreshSetHud()
    {
        if (settings.timeLimited)
        {
            float left = Mathf.Max(0f, timeLimitSec - (Time.time - setStartedAt));
            station.SetScreenText("SET " + (setIndex + 1) + "  " + Mathf.CeilToInt(left) + "s");
        }
        else
            station.SetScreenText("SET " + (setIndex + 1));
    }

    static GameObject TakeNext(List<GameObject> deck, GameObject[] source)
    {
        if (deck.Count == 0)
        {
            if (source == null || source.Length == 0)
                return null;
            deck.AddRange(source);
            Shuffle(deck);
        }

        GameObject go = deck[deck.Count - 1];
        deck.RemoveAt(deck.Count - 1);
        return go;
    }

    void TickSpawn()
    {
        if (spawnQueue.Count == 0)
            return;

        // Wait for Btn_Start_World before anything leaves the spawn.
        if (!BeltIsRunning)
            return;

        // Guided teaching can wait for queue room. Unguided keeps the belt feeding.
        if (!UseCatchFlow && (!BeltQueueHasRoom || CountItemsOnBelt() >= MaxBeltQueue))
            return;

        spawnTimer -= Time.deltaTime;
        if (spawnTimer > 0f)
            return;

        spawnTimer = CurrentSpawnInterval();
        SpawnSpec spec = spawnQueue.Dequeue();
        SpawnItem(spec);
    }

    float CurrentSpawnInterval()
    {
        float speed = Mathf.Max(0.01f, BeltFlowSpeed);
        return ReferenceSpawnInterval * (ReferenceBeltSpeed / speed);
    }

    int CountItemsOnBelt()
    {
        int n = 0;
        for (int i = 0; i < live.Count; i++)
        {
            ObjectPlacementGroceryItem item = live[i];
            if (item == null || item.Resolved || item.IsHeld)
                continue;
            n++;
        }

        return n;
    }

    /// <summary>Join end-of-belt queue. Slot 0 is front (grab first).</summary>
    public int JoinBeltQueue(ObjectPlacementGroceryItem item)
    {
        if (item == null)
            return -1;

        int existing = beltQueue.IndexOf(item);
        if (existing >= 0)
            return existing;

        if (beltQueue.Count >= MaxBeltQueue)
            return -1;

        beltQueue.Add(item);
        if (beltQueue.Count == 1 && Time.time > wrongControlFlashUntil)
            station.SetScreenText("GRAB · NON-DOMINANT HAND");
        return beltQueue.Count - 1;
    }

    /// <summary>
    /// Missed drop: always put item at the back of this set's line (may overflow MaxBeltQueue).
    /// Spaced slots avoid stacking on the stopper.
    /// </summary>
    public int RequeueAtEnd(ObjectPlacementGroceryItem item)
    {
        if (item == null)
            return -1;

        CompactBeltQueue();
        beltQueue.Remove(item);
        beltQueue.Add(item);
        return beltQueue.Count - 1;
    }

    public bool IsInBeltQueue(ObjectPlacementGroceryItem item)
    {
        return item != null && beltQueue.IndexOf(item) >= 0;
    }

    public void LeaveBeltQueue(ObjectPlacementGroceryItem item)
    {
        if (item == null)
            return;
        if (beltQueue.Remove(item))
            CompactBeltQueue();
    }

    void CompactBeltQueue()
    {
        for (int i = beltQueue.Count - 1; i >= 0; i--)
        {
            if (beltQueue[i] == null || beltQueue[i].Resolved)
                beltQueue.RemoveAt(i);
        }
    }

    public Vector3 GetBeltQueueWorldPosition(ObjectPlacementGroceryItem item)
    {
        int index = beltQueue.IndexOf(item);
        if (index < 0)
            index = Mathf.Max(0, beltQueue.Count);

        return GetBeltQueueSlotWorld(index);
    }

    public Vector3 GetBeltQueueSlotWorld(int index)
    {
        Transform belt;
        float dir;
        GetItemConveyor(out belt, out dir);
        if (belt == null && station != null)
            belt = station.ItemBelt;

        Vector3 anchor = beltStopper != null
            ? beltStopper.position
            : (belt != null ? ObjectPlacementStation.BeltStopPoint(belt, dir) : Vector3.zero);

        if (belt != null)
        {
            Vector3 local = belt.InverseTransformPoint(anchor);
            // Park just upstream of stopper; each slot further upstream.
            local.x -= dir * (0.07f + index * QueueSpacing);
            local.y = ObjectPlacementStation.GetBeltTopLocalY(belt);
            local.z = 0f;
            return belt.TransformPoint(local);
        }

        Vector3 right = Vector3.right;
        return anchor - right * dir * (0.07f + index * QueueSpacing) + Vector3.up * 0.02f;
    }

    public bool BeltQueueHasRoom => beltQueue.Count < MaxBeltQueue;

    public int BeltQueueCount => beltQueue.Count;

    void SpawnItem(SpawnSpec spec)
    {
        if (spec.template == null)
            return;

        Transform belt;
        float dir;
        GetItemConveyor(out belt, out dir);
        if (belt == null)
            belt = station.ItemBelt;

        Transform spawn = station.EnsureItemSpawn(dir);
        if (beltStopper == null)
            beltStopper = station.EnsureItemStopper(dir);

        GameObject go = ObjectPlacementItemLibrary.Spawn(spec.template, spec.kind, null);
        if (go == null)
            return;

        ObjectPlacementGroceryItem item = go.GetComponent<ObjectPlacementGroceryItem>();
        item.Bind(this);
        ObjectPlacementInputMode mode = ObjectPlacementPhaseConfig.ResolveInputMode(activePhase, spec.kind);
        bool fromBelow = ObjectPlacementPhaseConfig.RequiresApproachFromBelow(spec.kind);
        item.ApplyPhaseRules(mode, fromBelow);

        float speed = conveyor != null ? conveyor.BeltFlowSpeed : 0.10f;
        item.PlaceOnBelt(spawn, belt, dir, speed, beltStopper);
        live.Add(item);
    }

    public void OnWrongControl(ObjectPlacementGroceryItem item)
    {
        wrongControlFlashUntil = Time.time + 0.85f;
        SideFeedbackIndicator.ShowWrong();
        station.SetScreenText("USE GRAB · NON-DOMINANT HAND");
        if (ObjectPlacementGuidedMode.IsActive && ObjectPlacementGuidedCoach.Instance != null)
            ObjectPlacementGuidedCoach.Instance.OnWrongInput();
    }

    public void OnWrongInputMode(ObjectPlacementGroceryItem item, string hint)
    {
        wrongControlFlashUntil = Time.time + 0.95f;
        SideFeedbackIndicator.ShowWrong();
        if (ObjectPlacementGuidedMode.IsActive && ObjectPlacementGuidedCoach.Instance != null)
        {
            if (!string.IsNullOrEmpty(hint) && hint.IndexOf("below", System.StringComparison.OrdinalIgnoreCase) >= 0)
                ObjectPlacementGuidedCoach.Instance.OnWrongApproach();
            else
                ObjectPlacementGuidedCoach.Instance.OnWrongInput();
            return;
        }

        station.SetScreenText(string.IsNullOrEmpty(hint) ? "WRONG INPUT" : hint);
    }

    public void OnTimedWindowArmed(ObjectPlacementGroceryItem item)
    {
        if (item == null)
            return;
        wrongControlFlashUntil = Time.time + 0.4f;
        station.SetScreenText(ObjectPlacementPhaseConfig.InputHint(item.InputMode));
    }

    public void OnTimedWindowExpired(ObjectPlacementGroceryItem item)
    {
        wrongControlFlashUntil = Time.time + 0.9f;
        SideFeedbackIndicator.ShowWrong();
        station.SetScreenText("TOO SLOW");
        BallDropSounds.PlayMiss();
        if (ObjectPlacementGuidedMode.IsActive && ObjectPlacementGuidedCoach.Instance != null)
            ObjectPlacementGuidedCoach.Instance.OnTooSlow();
    }

    public bool IsFrontOfBeltQueue(ObjectPlacementGroceryItem item)
    {
        CompactBeltQueue();
        return item != null && beltQueue.Count > 0 && beltQueue[0] == item;
    }

    public void RequestScoreCheck(ObjectPlacementGroceryItem item)
    {
        if (item == null || item.Resolved)
            return;

        ScorePending pending = new ScorePending();
        pending.item = item;
        pending.at = Time.time + (UseCatchFlow ? 0.55f : ScoreDelay);
        scorePending.Add(pending);
    }

    void TickScorePending()
    {
        for (int i = scorePending.Count - 1; i >= 0; i--)
        {
            ScorePending pending = scorePending[i];
            if (pending.item == null || pending.item.Resolved)
            {
                scorePending.RemoveAt(i);
                continue;
            }

            if (Time.time < pending.at)
                continue;

            scorePending.RemoveAt(i);
            TryResolveDrop(pending.item);
        }
    }

    void TryResolveDrop(ObjectPlacementGroceryItem item)
    {
        if (item == null || item.Resolved || !setOpen)
            return;

        Transform box;
        bool correct;
        if (!TryScoreItem(item, out correct, out box))
        {
            if (UseCatchFlow)
            {
                item.StayMissedOnGround();
                if (!placed.Contains(item))
                    placed.Add(item);
                return;
            }

            // Guided teaching: return the item so the same step can be retried.
            item.ReturnToStopper();
            return;
        }

        item.SettleInBox(box, correct);
        if (!placed.Contains(item))
            placed.Add(item);
    }

    public void CollectUnpicked(ObjectPlacementGroceryItem item)
    {
        if (item == null || item.Resolved || item.IsFallingToMiss || !setOpen || !UseCatchFlow)
            return;

        EnsureCatchBox();
        item.DropOffBelt();
        if (!placed.Contains(item))
            placed.Add(item);
    }

    void EnsureCatchBox()
    {
        if (catchBox != null)
        {
            ObjectPlacementTrashBin existingBin = catchBox.GetComponent<ObjectPlacementTrashBin>();
            if (existingBin != null)
                existingBin.EnsureBuilt();
            return;
        }

        // Keep any Trash Bin the user already placed. Only spawn a default if none exists.
        catchBox = ObjectPlacementTrashBin.EnsureInScene(true);
    }

    public bool TryScoreItem(ObjectPlacementGroceryItem item, out bool correct, out Transform box)
    {
        correct = false;
        box = null;
        if (item == null)
            return false;

        Bounds itemBounds = GetWorldBounds(item.transform);
        Transform best = null;
        float bestDist = float.MaxValue;
        ConsiderBox(yellowCol, yellowBox, itemBounds, ref best, ref bestDist);
        ConsiderBox(redCol, redBox, itemBounds, ref best, ref bestDist);
        ConsiderBox(blueCol, blueBox, itemBounds, ref best, ref bestDist);
        ConsiderBox(greenCol, greenBox, itemBounds, ref best, ref bestDist);
        ConsiderBox(brownCol, brownBox, itemBounds, ref best, ref bestDist);
        if (best == null)
            return false;

        box = best;
        ObjectPlacementSortBox.BoxId needed = ObjectPlacementPhaseConfig.BoxForKind(item.Kind);
        Transform expected = BoxTransform(needed);
        correct = expected != null && best == expected;
        return true;
    }

    static void ConsiderBox(
        Collider col,
        Transform box,
        Bounds itemBounds,
        ref Transform best,
        ref float bestDist)
    {
        if (col == null || box == null || !box.gameObject.activeInHierarchy)
            return;
        if (!Overlaps(col.bounds, itemBounds))
            return;

        float d = Vector3.Distance(itemBounds.center, col.bounds.center);
        if (d >= bestDist)
            return;
        bestDist = d;
        best = box;
    }

    Transform BoxTransform(ObjectPlacementSortBox.BoxId id)
    {
        switch (id)
        {
            case ObjectPlacementSortBox.BoxId.Yellow: return yellowBox;
            case ObjectPlacementSortBox.BoxId.Red: return redBox;
            case ObjectPlacementSortBox.BoxId.Blue: return blueBox;
            case ObjectPlacementSortBox.BoxId.Green: return greenBox;
            case ObjectPlacementSortBox.BoxId.Brown: return brownBox;
            default: return null;
        }
    }

    static bool Overlaps(Bounds a, Bounds b)
    {
        Bounds expanded = a;
        expanded.Expand(0.12f);
        return expanded.Intersects(b);
    }

    public void OnItemResolved(ObjectPlacementGroceryItem item, bool correct)
    {
        LeaveBeltQueue(item);
        if (!setOpen)
            return;

        if (guidedLessonShell)
        {
            guidedTutorialItemLive = false;
            guidedLastTutorialCorrect = correct;
            placedTotal++;
            if (correct)
            {
                placedCorrect++;
                setCorrect++;
                BallDropSounds.PlayCatch();
                SideFeedbackIndicator.ShowCorrect();
                if (station != null)
                    station.SetScreenText("GOOD");
            }
            else
            {
                SideFeedbackIndicator.ShowWrong();
                BallDropSounds.PlayMiss();
                // Lesson Speak owns wrong-box VO; skip coach to avoid double audio.
                if (station != null)
                    station.SetScreenText("TRY AGAIN");
            }

            return;
        }

        placedTotal++;
        if (correct)
        {
            setCorrect++;
            placedCorrect++;
            BallDropSounds.PlayCatch();
            SideFeedbackIndicator.ShowCorrect();
        }
        else
        {
            setWrong++;
            BallDropSounds.PlayMiss();
            SideFeedbackIndicator.ShowWrong();
            if (ObjectPlacementGuidedMode.IsActive && ObjectPlacementGuidedCoach.Instance != null && item != null)
                ObjectPlacementGuidedCoach.Instance.OnWrongBox(item.Kind);
        }

        if (Time.time > wrongControlFlashUntil)
        {
            if (settings.timeLimited)
            {
                float left = Mathf.Max(0f, timeLimitSec - (Time.time - setStartedAt));
                station.SetScreenText("SET " + (setIndex + 1) + "  " + setCorrect + "/" + settings.itemsPerSet + "  " + Mathf.CeilToInt(left) + "s");
            }
            else
                station.SetScreenText("SET " + (setIndex + 1) + "  " + setCorrect + "/" + settings.itemsPerSet);
        }

        resolvedSinceSwap++;
        if (settings.swapBoxesEveryFive && resolvedSinceSwap >= 5)
        {
            resolvedSinceSwap = 0;
            SwapActiveBoxPositions();
            station.SetScreenText("BOXES MOVED");
            wrongControlFlashUntil = Time.time + 1.1f;
            if (ObjectPlacementGuidedMode.IsActive && ObjectPlacementGuidedCoach.Instance != null)
                ObjectPlacementGuidedCoach.Instance.OnBoxesMoved();
        }

        int remaining = 0;
        for (int i = 0; i < live.Count; i++)
        {
            if (live[i] != null && !live[i].Resolved)
                remaining++;
        }

        if (spawnQueue.Count == 0 && remaining == 0)
            FinishSet();
    }

    void FinishSet()
    {
        if (!setOpen || guidedLessonShell)
            return;

        // Bible: accuracy uses total assigned objects. Time-up leftovers and unspawned items are misses.
        ScoreUnresolvedAssignedAsMisses();
        ClearUnresolvedLive();
        spawnQueue.Clear();
        setOpen = false;

        if (setCorrect >= Mathf.CeilToInt(settings.itemsPerSet * 0.8f))
            station.SetScreenText("GREAT");
        else if (setCorrect >= Mathf.CeilToInt(settings.itemsPerSet * 0.5f))
            station.SetScreenText("GOOD");
        else
            station.SetScreenText("FAIR");

        setIndex++;
        if (setIndex >= settings.setCount)
        {
            if (settings.requireBoxDelivery)
                StartCoroutine(BeginBoxDeliveryAfterBeat());
            else
                StartCoroutine(EndRoundAfterBeat());
            return;
        }

        StartCoroutine(NextSetAfterBeat());
    }

    IEnumerator EndRoundAfterBeat()
    {
        yield return new WaitForSeconds(1.1f);
        EndRound();
    }

    IEnumerator NextSetAfterBeat()
    {
        yield return new WaitForSeconds(1.1f);
        BeginSet();
    }

    IEnumerator BeginBoxDeliveryAfterBeat()
    {
        yield return new WaitForSeconds(1.1f);
        BeginBoxDeliveryPhase();
    }

    void BeginBoxDeliveryPhase()
    {
        running = false;
        setOpen = false;
        boxDeliveryPhase = true;
        ClearUnresolvedLive();
        RebuildActiveSortBoxes();
        SetSortBoxesGrabEnabled(true);
        // Front may already be running; left belt stays off until a box is seated.
        if (conveyor != null)
            conveyor.SetLeftBeltActive(false);
        station.SetScreenText("BOTH HANDS → LEFT CONVEYOR");
    }

    public void OnSortBoxMissed(ObjectPlacementSortBox box)
    {
        if (!boxDeliveryPhase)
            return;
        station.SetScreenText("DROP ON LEFT CONVEYOR");
        if (guidedAwaitingBoxDelivery)
            GuidedFlowAssist.NoteCorrection();
    }

    public void OnSortBoxAccepted(ObjectPlacementSortBox box)
    {
        if (!boxDeliveryPhase)
            return;
        if (conveyor != null)
            conveyor.SetLeftBeltActive(true);
        station.SetScreenText("BOX LOADING…");
    }

    public void OnSortBoxDelivered(ObjectPlacementSortBox box)
    {
        if (!boxDeliveryPhase)
            return;

        boxesDelivered++;
        int remaining = 0;
        for (int i = 0; i < activeSortBoxes.Count; i++)
        {
            if (activeSortBoxes[i] != null && !activeSortBoxes[i].IsDelivered)
                remaining++;
        }

        if (remaining > 0)
        {
            station.SetScreenText("PUT NEXT BOX ON CONVEYOR");
            return;
        }

        // Guided teach step — lesson continues to Results (no Simulation practice).
        if (guidedAwaitingBoxDelivery)
        {
            GuidedFinishBoxDelivery();
            return;
        }

        EndRound();
    }

    void EndRound()
    {
        running = false;
        setOpen = false;
        boxDeliveryPhase = false;
        SetSortBoxesGrabEnabled(false);
        ScoreUnresolvedAssignedAsMisses();
        ClearUnresolvedLive();
        spawnQueue.Clear();
        if (conveyor != null)
            conveyor.StopConveyors();
        station.SetScreenText("DONE");
        if (ObjectPlacementGuidedMode.IsActive && ObjectPlacementGuidedCoach.Instance != null)
            ObjectPlacementGuidedCoach.Instance.OnRoundComplete();
        ShowResults();
    }

    void ShowResults()
    {
        if (resultsScreen == null)
            resultsScreen = FindNamed("ResultsScreen");
        if (resultsScreen == null)
            return;

        resultsScreen.SetActive(true);
        ColorSortResults results = resultsScreen.GetComponent<ColorSortResults>();
        if (results == null)
            results = resultsScreen.AddComponent<ColorSortResults>();

        float accuracy = placedTotal > 0 ? (100f * placedCorrect / placedTotal) : 0f;
        ColorSortReport report = new ColorSortReport();
        report.accuracy = accuracy;
        report.completionTime = Mathf.Max(0, Mathf.RoundToInt(Time.time - roundStartedAt));
        report.correct = placedCorrect;
        report.incorrect = Mathf.Max(0, placedTotal - placedCorrect);
        results.Show(report);
    }

    /// <summary>
    /// Count unpicked, falling, and unspawned assigned items as misses.
    /// Bible: (correct / total valid attempts) × 100, assigned objects included.
    /// </summary>
    void ScoreUnresolvedAssignedAsMisses()
    {
        int misses = 0;
        for (int i = 0; i < live.Count; i++)
        {
            ObjectPlacementGroceryItem item = live[i];
            if (item == null || item.Resolved)
                continue;
            misses++;
        }

        misses += spawnQueue.Count;
        if (misses <= 0)
            return;

        placedTotal += misses;
        setWrong += misses;
    }

    void ClearUnresolvedLive()
    {
        beltQueue.Clear();
        for (int i = 0; i < live.Count; i++)
        {
            ObjectPlacementGroceryItem item = live[i];
            if (item == null)
                continue;
            if (item.Resolved)
                continue;
            item.ForceResolve();
            Destroy(item.gameObject);
        }

        live.Clear();
    }

    void ClearPlacedInBoxes()
    {
        for (int i = 0; i < placed.Count; i++)
        {
            if (placed[i] != null)
                Destroy(placed[i].gameObject);
        }

        placed.Clear();
    }

    void EnsureCountdown()
    {
        if (countdownScreen != null && countdownText != null)
            return;

        countdownScreen = FindNamed("CountdownScreen");
        if (countdownScreen != null)
            countdownText = countdownScreen.GetComponentInChildren<TMP_Text>(true);

        if (countdownScreen != null && countdownText != null)
            return;

        GameObject screen = new GameObject("CountdownScreen", typeof(RectTransform));
        Canvas canvas = screen.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        RectTransform rect = screen.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(100f, 100f);
        rect.localScale = Vector3.one * 0.009f;

        GameObject label = new GameObject("CountdownText", typeof(RectTransform));
        label.transform.SetParent(screen.transform, false);
        countdownText = label.AddComponent<TextMeshProUGUI>();
        countdownText.alignment = TextAlignmentOptions.Center;
        countdownText.fontSize = 72;
        countdownScreen = screen;
        countdownScreen.SetActive(false);
    }

    static Bounds GetWorldBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(root.position, Vector3.one * 0.08f);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }

    void SwapActiveBoxPositions()
    {
        List<Transform> boxes = new List<Transform>();
        if (KindEnabled(ObjectPlacementGroceryKind.Fruit) && yellowBox != null) boxes.Add(yellowBox);
        if (KindEnabled(ObjectPlacementGroceryKind.Vegetable) && redBox != null) boxes.Add(redBox);
        if (KindEnabled(ObjectPlacementGroceryKind.Beverage) && blueBox != null) boxes.Add(blueBox);
        if (KindEnabled(ObjectPlacementGroceryKind.Fragile) && greenBox != null) boxes.Add(greenBox);
        if (KindEnabled(ObjectPlacementGroceryKind.Gadget) && brownBox != null) boxes.Add(brownBox);
        if (boxes.Count < 2)
            return;

        List<Vector3> positions = new List<Vector3>(boxes.Count);
        List<Quaternion> rotations = new List<Quaternion>(boxes.Count);
        for (int i = 0; i < boxes.Count; i++)
        {
            positions.Add(boxes[i].position);
            rotations.Add(boxes[i].rotation);
        }

        // Rotate placements so no box stays put when possible.
        for (int i = 0; i < boxes.Count; i++)
        {
            int src = (i + 1) % boxes.Count;
            boxes[i].SetPositionAndRotation(positions[src], rotations[src]);
        }
    }

    void RestoreBoxHomes()
    {
        RestoreHome(ObjectPlacementSortBox.BoxId.Yellow, yellowBox);
        RestoreHome(ObjectPlacementSortBox.BoxId.Red, redBox);
        RestoreHome(ObjectPlacementSortBox.BoxId.Blue, blueBox);
        RestoreHome(ObjectPlacementSortBox.BoxId.Green, greenBox);
        RestoreHome(ObjectPlacementSortBox.BoxId.Brown, brownBox);
    }

    void RestoreHome(ObjectPlacementSortBox.BoxId id, Transform box)
    {
        if (box == null || !boxHomePos.ContainsKey(id))
            return;
        box.SetPositionAndRotation(boxHomePos[id], boxHomeRot[id]);
    }

    static string ToRoman(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 1: return "I";
            case 2: return "II";
            case 3: return "III";
            case 4: return "IV";
            default: return phase.ToString();
        }
    }

    static void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            T tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }

    static GameObject FindNamed(string objectName)
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name == objectName)
                return transforms[i].gameObject;
        }

        return null;
    }
}
