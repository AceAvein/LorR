using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Super-Guided Pen Trace Phase I: welcome → pen demo → approach Table 1 → draw demo →
/// pick any pen → gated perfect trace → Results. No Start button. Never starts Simulation play.
/// Dr. Rivera stays at scene pose.
/// </summary>
public class PenTraceGuidedLesson : MonoBehaviour
{
    public static PenTraceGuidedLesson Instance { get; private set; }

    public bool IsRunning { get; private set; }
    public bool IsComplete { get; private set; }

    const float TableApproachRadius = 1.35f;

    PatternManager patterns;
    PathManager pathManager;
    PenSelect penSelect;
    Countdown countdown;
    DrRiveraAnimator rivera;
    GameObject talkCanvas;
    TMP_Text talkText;
    Coroutine lessonRoutine;
    InputAction leftTrigger;
    InputAction rightTrigger;
    bool awaitingTrace;
    bool lastTraceSuccess;
    float lastTraceScore;
    bool guidedOffPath;
    bool startRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreate(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => TryCreate(scene);

    static void TryCreate(Scene scene)
    {
        if (!scene.IsValid() || !ModuleScenes.IsPenTrace(scene.name))
            return;
        if (!PenTraceGuidedMode.IsActive)
            return;
        if (Object.FindAnyObjectByType<PenTraceGuidedLesson>() != null)
            return;

        GameObject host = new GameObject("PenTraceGuidedLesson");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<PenTraceGuidedLesson>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        patterns = Object.FindFirstObjectByType<PatternManager>(FindObjectsInactive.Include);
        pathManager = Object.FindFirstObjectByType<PathManager>(FindObjectsInactive.Include);
        penSelect = Object.FindFirstObjectByType<PenSelect>(FindObjectsInactive.Include);
        countdown = Object.FindFirstObjectByType<Countdown>(FindObjectsInactive.Include);
        ResolveRiveraAndTalk();
        SetTalkVisible(false);
        PenTraceWalk.MovementLocked = true;
        BindTriggers();
        StartCoroutine(BootLesson());
    }

    void OnEnable()
    {
        PathManager.PatternReachedEnd += OnPathReachedEnd;
        PathManager.GuidedOffPath += OnGuidedOffPath;
    }

    void OnDisable()
    {
        PathManager.PatternReachedEnd -= OnPathReachedEnd;
        PathManager.GuidedOffPath -= OnGuidedOffPath;
        UnbindTriggers();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        UnbindTriggers();
    }

    IEnumerator BootLesson()
    {
        // Scene spawn is start — do not teleport to the desk. Player walks to Table 1.
        yield return null;
        GameObject circle = GameObject.Find("Dialogue circle");
        if (circle != null)
            circle.SetActive(false);

        if (countdown != null && countdown.objectiveScreen != null)
            countdown.objectiveScreen.SetActive(false);

        HideResultsScreen();

        ScreenHudFit hud = Object.FindFirstObjectByType<ScreenHudFit>(FindObjectsInactive.Include);
        if (hud != null)
            hud.HideGameplay();

        PenTraceWalk.MovementLocked = true;
        yield return StoryCutsceneDirector.WaitUntilFinished();
        PenTraceWalk.MovementLocked = false;
        StoryCutsceneDirector.ShowObjectiveNow();
        while (!startRequested && !IsRunning && !IsComplete)
            yield return null;
        if (!IsRunning && !IsComplete)
            BeginLesson();
    }

    public void BeginFromStartButton()
    {
        if (IsRunning)
            return;
        startRequested = true;
    }

    void BeginLesson()
    {
        if (IsRunning)
            return;

        if (patterns == null)
            patterns = Object.FindFirstObjectByType<PatternManager>(FindObjectsInactive.Include);
        if (pathManager == null)
            pathManager = Object.FindFirstObjectByType<PathManager>(FindObjectsInactive.Include);
        if (penSelect == null)
            penSelect = Object.FindFirstObjectByType<PenSelect>(FindObjectsInactive.Include);
        if (countdown == null)
            countdown = Object.FindFirstObjectByType<Countdown>(FindObjectsInactive.Include);

        if (lessonRoutine != null)
            StopCoroutine(lessonRoutine);
        lessonRoutine = StartCoroutine(RunLesson());
    }

    IEnumerator RunLesson()
    {
        IsRunning = true;
        IsComplete = false;
        GuidedFlowAssist.Reset();
        int phase = PenTraceGuidedMode.ActivePhase;
        PenTraceGuidedBeat[] beats = PenTraceGuidedBeats.ForPhase(phase);

        if (countdown != null && countdown.objectiveScreen != null)
            countdown.objectiveScreen.SetActive(false);

        HideResultsScreen();

        if (patterns != null)
            patterns.BeginGuidedLessonShell();

        bool ndhRight = !ProfileManager.IsNonDominantLeft();
        if (penSelect != null)
        {
            // Pens visible for demos, but not grabbable until Dr. says to pick one.
            penSelect.PrepareGuidedPickup();
            penSelect.ShowStationPensLockedForDemo();
        }

        // Keep Dr. at scene pose — do not relocate.
        if (rivera != null)
        {
            rivera.PlayWelcome();
            yield return new WaitForSeconds(0.65f);
            rivera.SetTalking(true);
        }

        SetTalkVisible(true);

        for (int i = 0; i < beats.Length; i++)
        {
            PenTraceGuidedBeat beat = beats[i];
            if (beat.kind == PenTraceGuidedBeatKind.Talk)
            {
                if (beat.line == PenTraceGuidedDialogue.PickAnyPen ||
                    beat.line == PenTraceGuidedDialogue.ApproachTable1)
                {
                    Transform readyTarget = beat.line == PenTraceGuidedDialogue.PickAnyPen
                        ? GuidedTeach.FindPenStation()
                        : PenTraceBoards.FindSet(0);
                    yield return GuidedTeach.WaitUntilReady(readyTarget);
                    GuidedTeach.Highlight(readyTarget);
                }

                yield return Speak(beat.line);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (beat.kind == PenTraceGuidedBeatKind.PenSelectDemo)
            {
                yield return Speak(PenTraceGuidedDialogue.PenSelectDemoWatch);
                yield return PenTraceIntroDirector.PlayGuidedPenSelectDemo(this, Speak);
                if (rivera != null)
                {
                    rivera.Agree();
                    rivera.SetTalking(true);
                }

                yield return Speak(PenTraceGuidedDialogue.PenSelectDemoDone);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (beat.kind == PenTraceGuidedBeatKind.WaitNearTable)
            {
                Transform table = PenTraceBoards.FindSet(0);
                yield return GuidedTeach.WaitUntilReady(table);
                GuidedTeach.Highlight(table);
                if (rivera != null)
                    rivera.Agree();
                yield return new WaitForSeconds(beat.waitAfter);
                GuidedTeach.Clear();
                continue;
            }

            if (beat.kind == PenTraceGuidedBeatKind.DrawDemo)
            {
                yield return Speak(PenTraceGuidedDialogue.DrawDemoWatch);
                yield return PenTraceIntroDirector.PlayGuidedDrawDemo(this, Speak);
                if (rivera != null)
                {
                    rivera.Agree();
                    rivera.SetTalking(true);
                }

                yield return Speak(PenTraceGuidedDialogue.DrawDemoDone);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (beat.kind == PenTraceGuidedBeatKind.WaitPenPickup)
            {
                Transform pens = GuidedTeach.FindPenStation();
                yield return GuidedTeach.WaitUntilReady(pens);
                GuidedTeach.Highlight(pens);
                if (penSelect != null)
                    penSelect.AllowGuidedPlayerPickup();

                yield return WaitForPenPickupForever();
                GuidedTeach.Clear();
                if (rivera != null)
                    rivera.Agree();
                yield return new WaitForSeconds(beat.waitAfter);
                if (rivera != null)
                    rivera.SetTalking(true);
                continue;
            }

            if (beat.kind == PenTraceGuidedBeatKind.TriggerDemo)
            {
                // Legacy Phase II–IV path.
                Transform pens = GuidedTeach.FindPenStation();
                yield return GuidedTeach.WaitUntilReady(pens);
                GuidedTeach.Highlight(pens);
                yield return Speak(beat.line);
                if (penSelect != null)
                    penSelect.AllowGuidedPlayerPickup();
                yield return WaitForPenPickupForever();
                GuidedTeach.Clear();
                yield return WaitForTriggerSqueeze(ndhRight);
                if (rivera != null)
                    rivera.Agree();
                yield return new WaitForSeconds(beat.waitAfter);
                if (rivera != null)
                    rivera.SetTalking(true);
                continue;
            }

            // PlayerTrace
            if (rivera != null)
            {
                rivera.Point();
                yield return new WaitForSeconds(0.35f);
                rivera.SetTalking(true);
            }

            Transform board = PenTraceBoards.FindSet(0);
            yield return GuidedTeach.WaitUntilReady(board);
            GuidedTeach.Highlight(board);
            yield return Speak(beat.line);
            yield return WaitForSuccessfulTrace(beat);
            GuidedTeach.Clear();
            yield return Speak(PenTraceGuidedDialogue.NiceTrace);
            if (rivera != null)
                rivera.Agree();
            yield return new WaitForSeconds(beat.waitAfter);
            if (rivera != null)
                rivera.SetTalking(true);
        }

        if (patterns != null)
            patterns.HideGuidedPath();

        GuidedTeach.Clear();
        SetTalkVisible(false);
        if (rivera != null)
            rivera.PlayObserve();

        IsComplete = true;
        IsRunning = false;
        lessonRoutine = null;

        GuidedFlowAssist.SaveGuidedCompletion(ProgressionConfig.PenTrace, phase);
        if (patterns != null)
            patterns.EndGuidedLessonShowResults();
    }

    static void HideResultsScreen()
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && transforms[i].name == "ResultsScreen")
                transforms[i].gameObject.SetActive(false);
        }
    }

    static bool IsNearTable1()
    {
        Transform board = PenTraceBoards.FindSet(0);
        if (board == null)
            return true;

        Vector3 center = PenTraceBoards.BoardCenter(board);
        Vector3 player = GetPlayerFeet();
        Vector3 a = center;
        a.y = 0f;
        Vector3 b = player;
        b.y = 0f;
        return Vector3.Distance(a, b) <= TableApproachRadius;
    }

    static Vector3 GetPlayerFeet()
    {
        XROrigin xr = Object.FindFirstObjectByType<XROrigin>();
        if (xr != null)
        {
            Transform origin = xr.Origin != null ? xr.Origin.transform : xr.transform;
            if (xr.Camera != null)
            {
                Vector3 p = xr.Camera.transform.position;
                p.y = origin.position.y;
                return p;
            }

            return origin.position;
        }

        Camera cam = Camera.main;
        return cam != null ? cam.transform.position : Vector3.zero;
    }

    IEnumerator WaitForPenPickupForever()
    {
        if (penSelect == null)
            penSelect = Object.FindFirstObjectByType<PenSelect>(FindObjectsInactive.Include);
        if (penSelect == null)
            yield break;

        while (!penSelect.HasPen)
            yield return null;
    }

    IEnumerator WaitForTriggerSqueeze(bool rightHand)
    {
        bool armed = false;
        while (true)
        {
            bool down = ReadTrigger(rightHand);
            if (!down)
                armed = true;
            else if (armed)
                yield break;

            yield return null;
        }
    }

    IEnumerator WaitForSuccessfulTrace(PenTraceGuidedBeat beat)
    {
        const float retryDelay = 1.15f;
        float guideWidth = PenTracePhaseConfig.GuideWidth(PenTraceGuidedMode.ActivePhase);

        while (true)
        {
            if (patterns == null)
            {
                patterns = Object.FindFirstObjectByType<PatternManager>(FindObjectsInactive.Include);
                if (patterns == null)
                {
                    yield return Speak("Tracing system is missing. Stay here — retrying.");
                    yield return new WaitForSeconds(retryDelay);
                    continue;
                }
            }

            PenTraceRecipe recipe = new PenTraceRecipe
            {
                kind = beat.recipeKind,
                count = beat.recipeCount,
                amp = beat.amp,
                span = beat.span,
                passes = Mathf.Max(1, beat.passes),
                stars = beat.stars
            };

            lastTraceSuccess = false;
            lastTraceScore = 0f;
            guidedOffPath = false;
            awaitingTrace = true;
            patterns.ShowTutorialRecipe(recipe, guideWidth);

            if (rivera != null)
                rivera.PlayObserve();

            while (awaitingTrace)
            {
                if (guidedOffPath)
                {
                    guidedOffPath = false;
                    yield return SpeakRetryFeedback();
                    if (rivera != null)
                        rivera.PlayObserve();
                }

                yield return null;
            }

            if (lastTraceSuccess && lastTraceScore >= beat.minScore)
            {
                if (pathManager != null)
                    pathManager.CommitCurrentPattern();
                yield break;
            }

            // II-B-16: a failed Practice Set trace must be repeated.
            yield return SpeakRetryFeedback();
            yield return new WaitForSeconds(retryDelay);
        }
    }

    IEnumerator SpeakRetryFeedback()
    {
        GuidedFlowAssist.NoteCorrection();
        GuidedFlowAssist.NoteRetry();
        if (rivera != null)
            rivera.PlayObserve();

        string fail = PenTraceGuidedMode.ActivePhase <= 1
            ? PenTraceGuidedDialogue.OutsidePath
            : PenTraceGuidedDialogue.OutsideCurve;
        yield return Speak(fail);
        yield return Speak(PenTraceGuidedDialogue.TraceHerePrompt);
    }

    void OnGuidedOffPath()
    {
        if (!IsRunning || !awaitingTrace)
            return;

        guidedOffPath = true;
        lastTraceSuccess = false;
        lastTraceScore = 0f;
    }

    void OnPathReachedEnd()
    {
        if (!IsRunning || !awaitingTrace)
            return;

        awaitingTrace = false;
        lastTraceScore = pathManager != null ? pathManager.ScoreCurrentPattern() : 0f;
        lastTraceSuccess = true;

        // Guided: sound only — no on-screen rating / Great.
        PenSounds.PlayRating(lastTraceScore);
    }

    public IEnumerator Speak(string line)
    {
        if (string.IsNullOrEmpty(line))
            yield break;

        SetTalkVisible(true);
        if (rivera != null)
            rivera.SetTalking(true);

        RiveraDialoguePager.BeginLine(talkText);
        AudioClip voice = PenTraceGuidedVoices.ClipForLine(line);
        float voiceStart = Time.time;
        if (voice != null)
            PenTraceGuidedVoices.Play(voice);

        if (talkText == null)
        {
            Debug.Log("[PenTraceGuidedLesson] " + line);
            if (voice != null)
                yield return RiveraDialoguePager.WaitSkippable(Mathf.Max(0.2f, voice.length));
            else
                yield return RiveraDialoguePager.WaitSkippable(Mathf.Clamp(line.Length * 0.035f, 1.4f, 4.5f));
            yield break;
        }

        float fontSize = talkText.fontSize > 0.05f ? talkText.fontSize : 0.55f;
        yield return RiveraDialoguePager.TypePaged(talkText, line, fontSize, 42f, 1.35f);

        if (RiveraDialoguePager.LastLineSkipped)
            yield break;

        if (voice != null)
        {
            float remain = voice.length - (Time.time - voiceStart);
            if (remain > 0.05f)
                yield return RiveraDialoguePager.WaitSkippable(remain);
        }
        else
        {
            yield return RiveraDialoguePager.WaitSkippable(Mathf.Clamp(line.Length * 0.018f, 0.7f, 2.2f));
        }
    }

    void ResolveRiveraAndTalk()
    {
        GameObject riveraGo = GameObject.Find("Dr. Rivera");
        if (riveraGo == null)
            return;

        rivera = riveraGo.GetComponent<DrRiveraAnimator>();
        if (rivera == null)
            rivera = riveraGo.AddComponent<DrRiveraAnimator>();
        DrRiveraMotion.Ensure(riveraGo.transform);

        Transform root = riveraGo.transform;
        Transform talk = root.Find("Talk");
        if (talk == null)
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == "Talk")
                {
                    talk = all[i];
                    break;
                }
            }
        }

        if (talk == null)
            return;

        talkCanvas = talk.gameObject;
        talkText = RiveraDialogueSkip.FindTalkText(talk);
        RiveraDialogueSkip.EnsureForTalk(talkText);
        if (talkText == null)
            return;
        talkText.enableAutoSizing = false;
        talkText.textWrappingMode = TextWrappingModes.Normal;
        talkText.overflowMode = TextOverflowModes.Overflow;
    }

    void SetTalkVisible(bool on)
    {
        if (talkCanvas != null)
            talkCanvas.SetActive(on);
        if (!on && talkText != null)
            talkText.text = string.Empty;
    }

    void BindTriggers()
    {
        leftTrigger = new InputAction(type: InputActionType.Value, expectedControlType: "Axis");
        leftTrigger.AddBinding("<XRController>{LeftHand}/trigger");
        leftTrigger.Enable();

        rightTrigger = new InputAction(type: InputActionType.Value, expectedControlType: "Axis");
        rightTrigger.AddBinding("<XRController>{RightHand}/trigger");
        rightTrigger.Enable();
    }

    void UnbindTriggers()
    {
        if (leftTrigger != null)
        {
            leftTrigger.Disable();
            leftTrigger.Dispose();
            leftTrigger = null;
        }

        if (rightTrigger != null)
        {
            rightTrigger.Disable();
            rightTrigger.Dispose();
            rightTrigger = null;
        }
    }

    bool ReadTrigger(bool rightHand)
    {
        InputAction action = rightHand ? rightTrigger : leftTrigger;
        if (action == null)
            return false;
        return action.ReadValue<float>() >= 0.55f;
    }
}
