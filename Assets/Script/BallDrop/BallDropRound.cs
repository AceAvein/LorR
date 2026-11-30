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
    BallDropDistractor distractor;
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

        EnsureDistractor();
        if (distractor != null)
        {
            if (phaseSettings.useDistractor)
                distractor.Begin();
            else
                distractor.Stop();
        }

        ShowWristHud();
        RefreshHud();
        ApplySky(0);
    }

    void EnsureDistractor()
    {
        distractor = BallDropDistractor.Instance;
        if (distractor == null)
        {
            GameObject host = new GameObject("BallDropDistractor");
            distractor = host.AddComponent<BallDropDistractor>();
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
            RefreshHud();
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
        guidedLastTutorialSuccess = false;
        ActivePhase = BallDropPhaseConfig.ActivePhase;
        phaseSettings = BallDropPhaseConfig.Get(ActivePhase);
        records.Clear();
        wrongGrabs = 0;
        wrongActions = 0;
        elapsed = 0f;
        timeRemaining = 9999f;
        spawnedCount = 0;
        ended = false;
        running = true;
        actionFlash = "GUIDED";
        HideFeedback();
        ShowWristHud();
        if (system != null)
            system.StopSpawning();
        RefreshHud();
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

    public void EndGuidedLessonShell()
    {
        guidedLessonShell = false;
        guidedAwaitingTutorial = false;
        running = false;
        if (dropSystem != null)
            dropSystem.StopSpawning();
    }

    public void WrongGrab(DropBall ball)
    {
        if (!running || ball == null || ball.resolved)
            return;

        ball.wrongAttempts++;
        wrongGrabs++;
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
            BallDropSounds.PlayCatch();
            ShowFeedback(true);
            RefreshHud();
            return;
        }

        records.Add(MakeRecord(ball, true, reaction));
        BallDropSounds.PlayCatch();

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
            ShowFeedback(false);
            Destroy(ball.gameObject);
            RefreshHud();
            return;
        }

        records.Add(MakeRecord(ball, false, 0f));
        BallDropSounds.PlayMiss();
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
        if (distractor != null)
            distractor.Stop();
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

    public int DistractorHits => distractor != null ? distractor.promptsHit : 0;
    public int DistractorMisses => distractor != null ? distractor.promptsMissed : 0;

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
