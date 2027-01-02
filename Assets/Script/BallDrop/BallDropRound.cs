using System.Collections.Generic;
using TMPro;
using UnityEngine;

public struct BallRecord
{
    public bool forLeftHand;
    public int tier;
    public bool caught;
    public float reactionSeconds;
    public int wrongAttempts;
}

public struct BallDropReport
{
    public float interceptionRate;
    public int success;
    public int fail;
    public float averageReaction;
}

public class BallDropRound : MonoBehaviour
{
    public static BallDropRound Instance { get; private set; }

    public float timeLimit = 90f;
    public float catchBonus = 2f;

    public bool nonDominantIsLeft { get; private set; }
    public bool running { get; private set; }
    public bool IsRunning => running;
    public int ActivePhase { get; private set; } = 1;

    readonly List<BallRecord> records = new List<BallRecord>();

    TMP_Text timerText;
    readonly List<TMP_Text> levelValues = new List<TMP_Text>();
    readonly List<TMP_Text> timerValues = new List<TMP_Text>();
    readonly List<TMP_Text> ballsValues = new List<TMP_Text>();
    GameObject leftWristHud;
    GameObject rightWristHud;
    readonly List<GameObject> caughtImages = new List<GameObject>();
    readonly List<GameObject> missedImages = new List<GameObject>();
    GameObject resultsScreen;
    GameObject gameCanvas;
    BallDropSystem dropSystem;
    BallDropGameManager hud;
    BallDropPhaseSettings phaseSettings;

    float timeRemaining;
    float elapsed;
    float feedbackHideAt;
    int spawnedCount;
    int currentTier;
    int wrongGrabs;
    int wrongActions;
    bool ended;
    bool feedbackShowing;
    string actionFlash;
    float actionFlashUntil;

    bool guidedLessonShell;
    bool guidedAwaitingTutorial;
    bool guidedLastTutorialSuccess;
    bool guidedAwaitingStartButton;
    bool guidedAwaitingGesture;
    ReactionLightInputNeed guidedGestureNeed = ReactionLightInputNeed.Grip;
    float guidedGestureHeldFor;
    const float GuidedGestureHoldSeconds = 0.35f;
    const float GuidedGesturePressed = 0.4f;
    readonly List<GameObject> tutorialNotes = new List<GameObject>();

    void Awake()
    {
        Instance = this;
        hud = GetComponent<BallDropGameManager>();
        timerText = FindText("Text_Timer");
        FindTexts("Level Value", levelValues);
        FindTexts("Timer Value", timerValues);
        FindTexts("Balls Value", ballsValues);
        ResolveWristHuds();
        HideWristHud();
        FindNamed("Caught", caughtImages);
        FindNamed("Missed", missedImages);
        resultsScreen = FindNamedObject("ResultsScreen");
        if (resultsScreen != null)
            resultsScreen.SetActive(false);

        HideFeedback();
        timeRemaining = timeLimit;
        if (ProfileManager.TryGetNonDominantLeft(out bool leftHand))
            nonDominantIsLeft = leftHand;
        RefreshHud();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void SetNonDominantLeft(bool leftHand)
    {
        nonDominantIsLeft = leftHand;
    }

    public void Begin(BallDropSystem system, GameObject canvas)
    {
        dropSystem = system;
        gameCanvas = canvas;
        ActivePhase = BallDropPhaseConfig.ActivePhase;
        phaseSettings = BallDropPhaseConfig.Get(ActivePhase);
        BallDropSystem.CurrentBallTotal = phaseSettings.totalBalls;
        records.Clear();
        wrongGrabs = 0;
        wrongActions = 0;
        elapsed = 0f;
        timeLimit = phaseSettings.timeLimitSec;
        timeRemaining = timeLimit;
        spawnedCount = 0;
        currentTier = 0;
        ended = false;
        running = true;
        actionFlash = null;
        LevelVoices.Reset();
        HideFeedback();
        ScreenHudFit screenHud = FindFirstObjectByType<ScreenHudFit>(FindObjectsInactive.Include);
        if (screenHud != null)
            screenHud.ShowGameplay();

        if (hud != null)
            hud.ResetCount();

        ShowWristHud();
        RefreshHud();
        ApplySky(0);
        if (phaseSettings.useDistractor)
        {
            BallDropDistractorPrompt prompt = BallDropDistractorPrompt.Ensure();
            prompt.ResetCounts();
        }
    }

    public void HideWristHud()
    {
        ResolveWristHuds();
        if (leftWristHud != null)
            leftWristHud.SetActive(false);
        if (rightWristHud != null)
            rightWristHud.SetActive(false);
    }

    public void ShowWristHud()
    {
        ResolveWristHuds();
        if (leftWristHud != null)
            leftWristHud.SetActive(nonDominantIsLeft);
        if (rightWristHud != null)
            rightWristHud.SetActive(!nonDominantIsLeft);
    }

    void ResolveWristHuds()
    {
        if (leftWristHud != null && rightWristHud != null)
            return;

        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name != "Hand Canvas")
                continue;

            if (IsUnder(transforms[i], "Left Hand Model"))
                leftWristHud = transforms[i].gameObject;
            else if (IsUnder(transforms[i], "Right Hand Model"))
                rightWristHud = transforms[i].gameObject;
        }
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

    public void BallSpawned(int count, int tier)
    {
        BallSpawned(count, tier, BallDropAction.CatchGrip);
    }

    public void BallSpawned(int count, int tier, BallDropAction action)
    {
        spawnedCount = count;
        currentTier = tier;
        LevelVoices.PlayTier(Mathf.Clamp(ActivePhase - 1, 0, 2));
        ApplySky(Mathf.Clamp(ActivePhase - 1, 0, 2));
        actionFlash = BallDropPhaseConfig.ActionHint(action);
        actionFlashUntil = Time.time + 1.25f;
        RefreshHud();
    }

    public void WrongAction(DropBall ball, string hint)
    {
        if (!running || ball == null || ball.resolved)
            return;

        ball.wrongAttempts++;
        wrongActions++;
        SideFeedbackIndicator.ShowWrong();
        actionFlash = string.IsNullOrEmpty(hint) ? "WRONG ACTION" : hint;
        actionFlashUntil = Time.time + 0.9f;
        RefreshHud();
        // Guided lesson treats wrong action as fail for this drop (ball keeps falling / reject).
        // Miss path or later resolve will clear awaiting if needed.
    }

    static void ApplySky(int tier)
    {
        BallDropSky.ApplyCurrent(tier);
    }

    public void HideResults()
    {
        if (resultsScreen != null)
            resultsScreen.SetActive(false);
    }

    void Update()
    {
        if (GamePauseMenu.IsFrozen)
            return;

        if (feedbackShowing && Time.time >= feedbackHideAt)
            HideFeedback();

        if (!string.IsNullOrEmpty(actionFlash) && Time.time >= actionFlashUntil)
        {
            actionFlash = null;
            RefreshHud();
        }

        if (!running)
            return;

        if (guidedLessonShell)
        {
            if (guidedAwaitingGesture)
                PollGuidedGesture();
            return;
        }

        timeRemaining -= Time.deltaTime;
        elapsed += Time.deltaTime;

        if (timeRemaining <= 0f)
        {
            timeRemaining = 0f;
            RefreshHud();
            EndRound();
            return;
        }

        RefreshHud();
    }

    public void BeginGuidedLessonShell(BallDropSystem system)
    {
        dropSystem = system;
        guidedLessonShell = true;
        guidedAwaitingTutorial = false;
        guidedAwaitingStartButton = false;
        guidedAwaitingGesture = false;
        guidedGestureHeldFor = 0f;
        guidedLastTutorialSuccess = false;
        ActivePhase = BallDropPhaseConfig.ActivePhase;
        phaseSettings = BallDropPhaseConfig.Get(ActivePhase);
        records.Clear();
        wrongGrabs = 0;
        wrongActions = 0;
        elapsed = 0f;
        timeRemaining = 0f;
        spawnedCount = 0;
        ended = false;
        running = true;
        actionFlash = null;
        HideFeedback();
        HideWristHud();
        HideGameplayHud();
        SetPressHereVisible(false);
        if (system != null)
            system.StopSpawning();
        if (phaseSettings.useDistractor)
            BallDropDistractorPrompt.Ensure();
    }

    public void GuidedArmForTutorialDrop()
    {
        guidedLessonShell = true;
        guidedAwaitingTutorial = true;
        guidedLastTutorialSuccess = false;
        running = true;
        ended = false;
    }

    public bool GuidedAwaitingTutorialResult => guidedAwaitingTutorial;
    public bool GuidedLastTutorialSuccess => guidedLastTutorialSuccess;
    public bool GuidedAwaitingStartButton => guidedAwaitingStartButton;
    public bool GuidedAwaitingGesture => guidedAwaitingGesture;

    public void GuidedBeginAwaitGesture(ReactionLightInputNeed need)
    {
        if (!guidedLessonShell)
            BeginGuidedLessonShell(dropSystem);

        guidedAwaitingGesture = true;
        guidedGestureNeed = need;
        guidedGestureHeldFor = 0f;
        ShowGestureNote(need);
    }

    void PollGuidedGesture()
    {
        if (!guidedAwaitingGesture)
            return;

        // Match CatchGrip rules: Grip pressed is enough (Trigger may also be down).
        // Accept either controller so a wrong-hand squeeze still unlocks the teach step.
        if (GestureMatches(guidedGestureNeed, true) || GestureMatches(guidedGestureNeed, false))
        {
            guidedGestureHeldFor += Time.deltaTime;
            if (guidedGestureHeldFor >= GuidedGestureHoldSeconds)
            {
                guidedAwaitingGesture = false;
                guidedGestureHeldFor = 0f;
                ClearTutorialNotes();
                // Guided: sound only — no Caught / Great on screen.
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
        float g = BallDropControllerInput.ReadGrip(leftHand);
        float t = BallDropControllerInput.ReadTrigger(leftHand);
        switch (need)
        {
            case ReactionLightInputNeed.Trigger:
                // Pinch teach: Trigger pressed is enough (same as CatchTrigger).
                return t >= GuidedGesturePressed;
            case ReactionLightInputNeed.Grip:
                // Catch teach: Grip pressed is enough (Trigger often rides along).
                return g >= GuidedGesturePressed;
            default:
                return g >= GuidedGesturePressed || t >= GuidedGesturePressed;
        }
    }

    void ShowGestureNote(ReactionLightInputNeed need)
    {
        ClearTutorialNotes();
        bool ndhLeft = nonDominantIsLeft;
        if (ProfileManager.TryGetNonDominantLeft(out bool leftHand))
            ndhLeft = leftHand;
        // WritingController(rightHand) — NDH left → false.
        Transform hand = PlayerHands.WritingController(!ndhLeft);
        if (hand == null)
            return;
        AttachTutorialNote(hand, BallDropGuidedDialogue.GestureNote(need), new Color(0.35f, 0.85f, 1f));
    }

    void AttachTutorialNote(Transform anchor, string text, Color color)
    {
        if (anchor == null || string.IsNullOrEmpty(text))
            return;

        GameObject note = new GameObject("TutorialBallNote");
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
            BeginGuidedLessonShell(dropSystem);

        guidedAwaitingStartButton = true;
        SetPressHereVisible(true);
    }

    public bool GuidedConsumeStartButtonPress()
    {
        if (!guidedAwaitingStartButton)
            return false;

        guidedAwaitingStartButton = false;
        SetPressHereVisible(false);
        ClearTutorialNotes();
        // Guided: sound only — no Caught / Great on screen.
        BallDropSounds.PlayCatch();
        return true;
    }

    /// <summary>Scene "Press Here!" near StartButton (Guided Start step).</summary>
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
            if (all[i].parent != null &&
                (all[i].parent.name == "StartButton" || all[i].parent.name.Contains("Start")))
                underStart = all[i];
        }
        return underStart != null ? underStart : any;
    }

    /// <summary>Guided tutorial finished — results + Proceed Simulation. No timed practice.</summary>
    public void EndGuidedLessonShowResults()
    {
        guidedLessonShell = false;
        guidedAwaitingTutorial = false;
        guidedAwaitingStartButton = false;
        guidedAwaitingGesture = false;
        guidedGestureHeldFor = 0f;
        ClearTutorialNotes();
        SetPressHereVisible(false);
        running = false;
        ended = true;
        if (dropSystem != null)
            dropSystem.StopSpawning();
        HideWristHud();
        HideGameplayHud();
        actionFlash = null;

        if (resultsScreen == null)
            resultsScreen = FindNamedObject("ResultsScreen");
        if (resultsScreen == null)
            return;

        resultsScreen.SetActive(true);
        BallDropResults results = resultsScreen.GetComponent<BallDropResults>();
        if (results == null)
            results = resultsScreen.AddComponent<BallDropResults>();
        results.Show(BuildReport());
    }

    /// <summary>Obsolete path — Guided must not start Simulation play.</summary>
    public void EndGuidedLessonAndStartPractice()
    {
        EndGuidedLessonShowResults();
    }

    public void EndGuidedLessonShell()
    {
        guidedLessonShell = false;
        guidedAwaitingTutorial = false;
        guidedAwaitingStartButton = false;
        guidedAwaitingGesture = false;
        ClearTutorialNotes();
        SetPressHereVisible(false);
        running = false;
        if (dropSystem != null)
            dropSystem.StopSpawning();
    }

    void HideGameplayHud()
    {
        ScreenHudFit hud = FindFirstObjectByType<ScreenHudFit>(FindObjectsInactive.Include);
        if (hud != null)
            hud.HideGameplay();
    }

    public void WrongGrab(DropBall ball)
    {
        if (!running || ball == null || ball.resolved)
            return;

        ball.wrongAttempts++;
        wrongGrabs++;
        SideFeedbackIndicator.ShowWrong();
    }

    public void Catch(DropBall ball)
    {
        if (ball == null || ball.resolved)
            return;

        ball.resolved = true;
        float reaction = ball.spawnedAt <= 0f ? 0f : Time.time - ball.spawnedAt;

        if (guidedLessonShell)
        {
            guidedAwaitingTutorial = false;
            guidedLastTutorialSuccess = true;
            // Guided: sound only — no Caught / Great on screen.
            BallDropSounds.PlayCatch();
            SideFeedbackIndicator.ShowCorrect();
            records.Add(MakeRecord(ball, true, reaction));
            return;
        }

        records.Add(MakeRecord(ball, true, reaction));
        BallDropSounds.PlayCatch();
        SideFeedbackIndicator.ShowCorrect();

        if (running)
            timeRemaining += catchBonus;

        if (hud != null)
            hud.AddIntercepted();

        ShowFeedback(true);
        RefreshHud();
        TryFinishDeck();
    }

    public void Miss(DropBall ball)
    {
        if (!running || ball == null || ball.resolved)
            return;

        ball.resolved = true;

        if (guidedLessonShell)
        {
            guidedAwaitingTutorial = false;
            guidedLastTutorialSuccess = false;
            BallDropSounds.PlayMiss();
            SideFeedbackIndicator.ShowWrong();
            ShowFeedback(false);
            records.Add(MakeRecord(ball, false, 0f));
            Destroy(ball.gameObject);
            RefreshHud();
            return;
        }

        records.Add(MakeRecord(ball, false, 0f));
        BallDropSounds.PlayMiss();
        SideFeedbackIndicator.ShowWrong();
        ShowFeedback(false);
        Destroy(ball.gameObject);
        TryFinishDeck();
    }

    void TryFinishDeck()
    {
        if (guidedLessonShell)
            return;
        if (!running || records.Count < BallDropSystem.BallTotal)
            return;

        EndRound();
    }

    public void StopSpawning()
    {
        if (dropSystem != null)
            dropSystem.StopSpawning();
    }

    void EndRound()
    {
        if (ended)
            return;

        ended = true;
        running = false;
        StopSpawning();
        if (BallDropDistractorPrompt.Instance != null)
            BallDropDistractorPrompt.Instance.Hide();
        ResolveLeftovers();

        BallDropWalk walk = BallDropWalk.FindActive();
        if (walk != null)
            walk.SetWalkLocked(false);

        if (gameCanvas != null)
            gameCanvas.SetActive(false);

        if (resultsScreen == null)
            resultsScreen = FindNamedObject("ResultsScreen");

        if (resultsScreen == null)
            return;

        resultsScreen.SetActive(true);
        BallDropResults results = resultsScreen.GetComponent<BallDropResults>();
        if (results == null)
            results = resultsScreen.AddComponent<BallDropResults>();

        results.Show(BuildReport());
    }

    void ResolveLeftovers()
    {
        DropBall[] balls = FindObjectsByType<DropBall>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < balls.Length; i++)
        {
            DropBall ball = balls[i];
            if (ball == null || ball.resolved)
                continue;

            ball.resolved = true;
            records.Add(MakeRecord(ball, false, 0f));
            Destroy(ball.gameObject);
        }
    }

    BallDropReport BuildReport()
    {
        int caught = 0;
        float reactionSum = 0f;

        for (int i = 0; i < records.Count; i++)
        {
            BallRecord record = records[i];
            if (!record.caught)
                continue;

            caught++;
            reactionSum += record.reactionSeconds;
        }

        int spawned = records.Count;
        BallDropReport report = new BallDropReport();
        report.success = caught;
        report.fail = Mathf.Max(0, spawned - caught);
        report.interceptionRate = spawned == 0 ? 0f : caught * 100f / spawned;
        report.averageReaction = caught == 0 ? 0f : reactionSum / caught;
        return report;
    }

    string LastBallText()
    {
        if (records.Count == 0)
            return "None";

        BallRecord record = records[records.Count - 1];
        string hand = record.forLeftHand == nonDominantIsLeft ? "Non-dominant" : "Dominant";
        string outcome = "Missed";
        if (record.caught)
            outcome = "Correct";
        else if (record.wrongAttempts > 0)
            outcome = "Wrong hand";

        return outcome + " · " + hand;
    }

    static BallRecord MakeRecord(DropBall ball, bool caught, float reaction)
    {
        BallRecord record = new BallRecord();
        record.forLeftHand = ball.forLeftHand;
        record.tier = ball.tier;
        record.caught = caught;
        record.reactionSeconds = reaction;
        record.wrongAttempts = ball.wrongAttempts;
        return record;
    }

    static int TierPoints(int tier)
    {
        if (tier <= 0)
            return 10;
        if (tier == 1)
            return 20;
        return 30;
    }

    void RefreshHud()
    {
        int seconds = Mathf.Max(0, Mathf.CeilToInt(timeRemaining));

        if (timerText == null)
            timerText = FindText("Text_Timer");
        if (timerText != null)
            timerText.text = "Time: " + seconds;

        if (levelValues.Count == 0)
            FindTexts("Level Value", levelValues);
        string levelLabel = !string.IsNullOrEmpty(actionFlash)
            ? actionFlash
            : BallDropPhaseConfig.PhaseLabel(ActivePhase);
        SetTexts(levelValues, levelLabel);

        if (timerValues.Count == 0)
            FindTexts("Timer Value", timerValues);
        SetTexts(timerValues, seconds.ToString());

        if (ballsValues.Count == 0)
            FindTexts("Balls Value", ballsValues);
        SetTexts(ballsValues, spawnedCount + "/" + BallDropSystem.CurrentBallTotal);
    }

    void ShowFeedback(bool caught)
    {
        if (caughtImages.Count == 0)
            FindNamed("Caught", caughtImages);
        if (missedImages.Count == 0)
            FindNamed("Missed", missedImages);

        SetActive(caughtImages, caught);
        SetActive(missedImages, !caught);

        feedbackHideAt = Time.time + 1f;
        feedbackShowing = true;
    }

    void HideFeedback()
    {
        feedbackShowing = false;
        SetActive(caughtImages, false);
        SetActive(missedImages, false);
    }

    static string TierName(int tier)
    {
        return BallDropPhaseConfig.PhaseLabel(tier + 1);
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

    static TMP_Text FindText(string objectName)
    {
        TMP_Text[] labels = FindObjectsByType<TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < labels.Length; i++)
        {
            if (labels[i].gameObject.name == objectName)
                return labels[i];
        }

        return null;
    }

    static GameObject FindNamedObject(string objectName)
    {
        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name == objectName)
                return transforms[i].gameObject;
        }

        return null;
    }

    static void FindNamed(string objectName, List<GameObject> results)
    {
        results.Clear();
        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name == objectName)
                results.Add(transforms[i].gameObject);
        }
    }

    static void SetActive(List<GameObject> images, bool active)
    {
        for (int i = 0; i < images.Count; i++)
        {
            if (images[i] != null)
                images[i].SetActive(active);
        }
    }
}
