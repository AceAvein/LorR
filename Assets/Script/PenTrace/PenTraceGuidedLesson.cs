using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Super-Guided Pen Trace: Dr. Rivera Talk + Trigger demo + gated paths before free practice.
/// </summary>
public class PenTraceGuidedLesson : MonoBehaviour
{
    public static PenTraceGuidedLesson Instance { get; private set; }

    public bool IsRunning { get; private set; }
    public bool IsComplete { get; private set; }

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
        PenTraceWalk.MovementLocked = false;
        BindTriggers();
        StartCoroutine(PlaceAtDesk());
    }

    void OnEnable()
    {
        PathManager.PatternReachedEnd += OnPathReachedEnd;
    }

    void OnDisable()
    {
        PathManager.PatternReachedEnd -= OnPathReachedEnd;
        UnbindTriggers();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
        UnbindTriggers();
    }

    IEnumerator PlaceAtDesk()
    {
        yield return null;

        Transform board = PenTraceBoards.FindSet(0);
        GameObject circle = GameObject.Find("Dialogue circle");
        Vector3 feet;
        Vector3 lookAt;

        if (board != null)
        {
            Vector3 center = PenTraceBoards.BoardCenter(board);
            Vector3 facing = PenTraceBoards.BoardFacing(board);
            feet = center - facing * 0.55f;
            feet.y = board.position.y;
            lookAt = center;
        }
        else if (circle != null)
        {
            feet = circle.transform.position;
            lookAt = feet + Vector3.forward;
        }
        else
        {
            yield break;
        }

        XROrigin xr = Object.FindFirstObjectByType<XROrigin>();
        if (xr == null)
            yield break;

        Transform origin = xr.Origin != null ? xr.Origin.transform : xr.transform;
        Transform head = xr.Camera != null ? xr.Camera.transform : null;
        CharacterController character = origin.GetComponent<CharacterController>();
        if (character == null)
            character = origin.GetComponentInChildren<CharacterController>();

        bool had = character != null && character.enabled;
        if (had)
            character.enabled = false;

        Vector3 camOffset = Vector3.zero;
        if (head != null)
        {
            camOffset = head.position - origin.position;
            camOffset.y = 0f;
        }

        Vector3 target = feet - camOffset;
        target.y = feet.y;
        origin.position = target;

        Vector3 flat = lookAt - feet;
        flat.y = 0f;
        if (flat.sqrMagnitude > 0.01f && head != null)
        {
            float yaw = Quaternion.LookRotation(flat.normalized, Vector3.up).eulerAngles.y;
            float delta = Mathf.DeltaAngle(head.eulerAngles.y, yaw);
            origin.Rotate(0f, delta, 0f, Space.World);
        }

        if (had)
            character.enabled = true;

        if (circle != null)
            circle.SetActive(false);
    }

    public void BeginFromStartButton()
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

        if (patterns != null)
            patterns.BeginGuidedLessonShell();

        bool ndhRight = !ProfileManager.IsNonDominantLeft();
        if (penSelect != null)
            penSelect.PrepareGuidedPickup();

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
                yield return Speak(beat.line);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (beat.kind == PenTraceGuidedBeatKind.TriggerDemo)
            {
                yield return Speak(beat.line);
                yield return WaitForPenPickup();
                yield return WaitForTriggerSqueeze(ndhRight);
                if (rivera != null)
                    rivera.Agree();
                yield return new WaitForSeconds(beat.waitAfter);
                if (rivera != null)
                    rivera.SetTalking(true);
                continue;
            }

            if (rivera != null)
            {
                rivera.Point();
                yield return new WaitForSeconds(0.4f);
                rivera.SetTalking(true);
            }

            yield return Speak(beat.line);
            yield return WaitForSuccessfulTrace(beat);
            if (rivera != null)
                rivera.Agree();
            yield return new WaitForSeconds(beat.waitAfter);
            if (rivera != null)
                rivera.SetTalking(true);
        }

        if (patterns != null)
            patterns.HideGuidedPath();

        SetTalkVisible(false);
        if (rivera != null)
            rivera.PlayObserve();

        IsComplete = true;
        IsRunning = false;
        lessonRoutine = null;

        if (patterns != null)
            patterns.EndGuidedLessonAndStartPractice();
        else if (countdown != null)
            countdown.StartCountdown();
    }

    IEnumerator WaitForPenPickup()
    {
        if (penSelect == null)
            penSelect = Object.FindFirstObjectByType<PenSelect>(FindObjectsInactive.Include);
        if (penSelect == null)
            yield break;

        float until = Time.time + 20f;
        while (!penSelect.HasPen && Time.time < until)
            yield return null;

        if (!penSelect.HasPen)
            penSelect.EquipGuidedPencil(!ProfileManager.IsNonDominantLeft());
    }

    IEnumerator WaitForTriggerSqueeze(bool rightHand)
    {
        bool armed = false;
        while (true)
        {
            bool down = ReadTrigger(rightHand);
            if (!down)
            {
                armed = true;
            }
            else if (armed)
            {
                yield break;
            }

            yield return null;
        }
    }

    IEnumerator WaitForSuccessfulTrace(PenTraceGuidedBeat beat)
    {
        const float retryDelay = 1.0f;
        float guideWidth = PenTracePhaseConfig.GuideWidth(PenTraceGuidedMode.ActivePhase);

        while (true)
        {
            if (patterns == null)
                yield break;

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
            awaitingTrace = true;
            patterns.ShowTutorialRecipe(recipe, guideWidth);

            while (awaitingTrace)
                yield return null;

            if (lastTraceSuccess && lastTraceScore >= beat.minScore)
                yield break;

            GuidedFlowAssist.NoteCorrection();
            GuidedFlowAssist.NoteRetry();
            string fail = PenTraceGuidedMode.ActivePhase <= 1
                ? PenTraceGuidedDialogue.OutsidePath
                : PenTraceGuidedDialogue.OutsideCurve;
            yield return Speak(fail);
            yield return new WaitForSeconds(retryDelay);
        }
    }

    void OnPathReachedEnd()
    {
        if (!IsRunning || !awaitingTrace)
            return;

        awaitingTrace = false;
        lastTraceScore = pathManager != null ? pathManager.ScoreCurrentPattern() : 0f;
        lastTraceSuccess = true;

        TracingTimer timer = Object.FindFirstObjectByType<TracingTimer>(FindObjectsInactive.Include);
        PenSounds.PlayRating(lastTraceScore);
        if (timer != null)
            timer.ShowPatternRating(lastTraceScore);
    }

    IEnumerator Speak(string line)
    {
        if (string.IsNullOrEmpty(line))
            yield break;

        SetTalkVisible(true);
        if (rivera != null)
            rivera.SetTalking(true);

        if (talkText == null)
        {
            Debug.Log("[PenTraceGuidedLesson] " + line);
            yield return new WaitForSeconds(Mathf.Clamp(line.Length * 0.035f, 1.4f, 4.5f));
            yield break;
        }

        float fontSize = talkText.fontSize > 0.05f ? talkText.fontSize : 0.55f;
        yield return RiveraDialoguePager.TypePaged(talkText, line, fontSize, 42f, 1.35f);
        yield return new WaitForSeconds(Mathf.Clamp(line.Length * 0.018f, 0.7f, 2.2f));
    }

    void ResolveRiveraAndTalk()
    {
        GameObject riveraGo = GameObject.Find("Dr. Rivera");
        if (riveraGo == null)
            return;

        rivera = riveraGo.GetComponent<DrRiveraAnimator>();
        if (rivera == null)
            rivera = riveraGo.AddComponent<DrRiveraAnimator>();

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
        talkText = talk.GetComponentInChildren<TMP_Text>(true);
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
