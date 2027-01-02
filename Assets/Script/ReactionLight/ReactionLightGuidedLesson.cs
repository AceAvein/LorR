using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Super-Guided Reaction Light: welcome → teach → demo → gated Start → gated poke → end UI.
/// Never starts formal Simulation play.
/// </summary>
public class ReactionLightGuidedLesson : MonoBehaviour
{
    public static ReactionLightGuidedLesson Instance { get; private set; }

    public bool IsRunning { get; private set; }
    public bool IsComplete { get; private set; }

    ReactionLightRound round;
    DrRiveraAnimator rivera;
    GameObject talkCanvas;
    TMP_Text talkText;
    Coroutine lessonRoutine;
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
        if (!scene.IsValid() || !ModuleScenes.IsReactionLight(scene.name))
            return;
        if (!ReactionLightGuidedMode.IsActive)
            return;
        if (Object.FindAnyObjectByType<ReactionLightGuidedLesson>() != null)
            return;

        GameObject host = new GameObject("ReactionLightGuidedLesson");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ReactionLightGuidedLesson>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        round = Object.FindAnyObjectByType<ReactionLightRound>();
        ResolveRiveraAndTalk();
        SetTalkVisible(false);
        ReactionLightWalk.MovementLocked = true;
        StartCoroutine(BootLesson());
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    IEnumerator BootLesson()
    {
        // Scene authored spawn (PlayerSpawnMarker / XR Origin) is the Guided start — do not teleport.
        yield return null;
        if (round == null)
            round = Object.FindAnyObjectByType<ReactionLightRound>();
        GameObject circle = GameObject.Find("Dialogue circle");
        if (circle != null)
            circle.SetActive(false);
        // Press Here! starts hidden; only shown on gated Start step.
        round?.SetPressHereVisible(false);

        ReactionLightWalk.MovementLocked = true;
        yield return StoryCutsceneDirector.WaitUntilFinished();
        ReactionLightWalk.MovementLocked = false;
        StoryCutsceneDirector.ShowObjectiveNow();
        while (!startRequested && !IsRunning && !IsComplete)
            yield return null;
        if (!IsRunning && !IsComplete)
            BeginLesson();
    }

    /// <summary>Objective Start after the story cutscene begins the Guided lesson.</summary>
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
        if (round == null)
            round = Object.FindAnyObjectByType<ReactionLightRound>();
        if (lessonRoutine != null)
            StopCoroutine(lessonRoutine);
        lessonRoutine = StartCoroutine(RunLesson());
    }

    IEnumerator RunLesson()
    {
        IsRunning = true;
        IsComplete = false;
        GuidedFlowAssist.Reset();
        int phase = ReactionLightGuidedMode.ActivePhase;
        ReactionLightGuidedBeat[] beats = ReactionLightGuidedBeats.ForPhase(phase);

        if (round != null)
            round.BeginGuidedLessonShell();

        GameObject objective = GameObject.Find("ObjectiveScreen");
        if (objective != null)
            objective.SetActive(false);

        if (rivera != null)
        {
            rivera.PlayWelcome();
            yield return new WaitForSeconds(0.65f);
            rivera.SetTalking(true);
        }

        SetTalkVisible(true);

        for (int i = 0; i < beats.Length; i++)
        {
            ReactionLightGuidedBeat beat = beats[i];
            if (beat.kind == ReactionLightGuidedBeatKind.Talk)
            {
                if (beat.line == ReactionLightGuidedDialogue.TeachStartButton ||
                    beat.line == ReactionLightGuidedDialogue.PressStartNow)
                {
                    Transform startTalk = GuidedTeach.FindStartButton();
                    yield return GuidedTeach.WaitUntilReady(startTalk);
                    GuidedTeach.Highlight(startTalk);
                }

                yield return Speak(beat.line);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (beat.kind == ReactionLightGuidedBeatKind.HandDemo)
            {
                yield return Speak(ReactionLightGuidedDialogue.HandDemoWatch);
                if (rivera != null)
                {
                    rivera.Point();
                    yield return new WaitForSeconds(0.35f);
                }

                yield return ReactionLightIntroDirector.PlayGuidedHandDemo(this, Speak);
                if (rivera != null)
                {
                    rivera.Agree();
                    rivera.SetTalking(true);
                }

                yield return Speak(ReactionLightGuidedDialogue.HandDemoDone);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (beat.kind == ReactionLightGuidedBeatKind.WaitStartButton)
            {
                Transform startButton = GuidedTeach.FindStartButton();
                yield return GuidedTeach.WaitUntilReady(startButton);
                GuidedTeach.Highlight(startButton);
                yield return WaitForStartButtonPress();
                GuidedTeach.Clear();
                if (rivera != null)
                    rivera.Agree();
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (beat.kind == ReactionLightGuidedBeatKind.WaitGesture)
            {
                GuidedTeach.HighlightHand();
                yield return Speak(beat.line);
                yield return WaitForControllerGesture(beat);
                GuidedTeach.Clear();
                if (rivera != null)
                    rivera.Agree();
                yield return new WaitForSeconds(beat.waitAfter);
                if (rivera != null)
                    rivera.SetTalking(true);
                continue;
            }

            // PlayerFlash — gated board poke; no advance until success.
            if (rivera != null)
            {
                rivera.Point();
                yield return new WaitForSeconds(0.35f);
                rivera.SetTalking(true);
            }

            Transform board = GuidedTeach.FindReactionBoard();
            yield return GuidedTeach.WaitUntilReady(board);
            yield return Speak(beat.line);
            yield return WaitForSuccessfulFlash(beat);
            GuidedTeach.Clear();
            if (rivera != null)
                rivera.Agree();
            yield return new WaitForSeconds(beat.waitAfter);
            if (rivera != null)
                rivera.SetTalking(true);
        }

        GuidedTeach.Clear();
        SetTalkVisible(false);
        if (rivera != null)
            rivera.PlayObserve();

        IsComplete = true;
        IsRunning = false;
        lessonRoutine = null;

        GuidedFlowAssist.SaveGuidedCompletion(ProgressionConfig.ReactionLight, phase);
        if (round != null)
            round.EndGuidedLessonShowResults();
    }

    IEnumerator WaitForStartButtonPress()
    {
        if (round == null)
            yield break;

        round.GuidedBeginAwaitStartButton(ReactionLightGuidedDialogue.StartButtonNote);
        while (round.GuidedAwaitingStartButton)
            yield return null;
    }

    IEnumerator WaitForControllerGesture(ReactionLightGuidedBeat beat)
    {
        if (round == null)
            yield break;

        round.GuidedBeginAwaitGesture(beat.need);
        while (round.GuidedAwaitingGesture)
            yield return null;
    }

    IEnumerator WaitForSuccessfulFlash(ReactionLightGuidedBeat beat)
    {
        const float retryDelay = 1.0f;
        while (true)
        {
            if (round == null)
                yield break;

            round.GuidedSpawnTutorialFlash(beat);
            Transform live = round.GuidedLiveTargetTransform();
            GuidedTeach.Highlight(live != null ? live : GuidedTeach.FindReactionBoard());
            while (round.GuidedAwaitingTutorialResult)
                yield return null;

            if (round.GuidedLastTutorialSuccess)
                yield break;

            GuidedFlowAssist.NoteCorrection();
            GuidedFlowAssist.NoteRetry();
            int phase = ReactionLightGuidedMode.ActivePhase;
            string fail;
            if (round.GuidedLastWasDistraction)
                fail = ReactionLightGuidedDialogue.Distraction;
            else if (round.GuidedLastWasMiss)
                fail = phase >= 4 ? ReactionLightGuidedDialogue.MissedPhase4
                    : phase == 3 ? ReactionLightGuidedDialogue.MissedPhase3
                    : phase == 1 ? ReactionLightGuidedDialogue.MissedPhase1
                    : ReactionLightGuidedDialogue.Missed;
            else if (phase >= 4)
                fail = ReactionLightGuidedDialogue.WrongInputPhase4;
            else if (phase == 3)
                fail = ReactionLightGuidedDialogue.WrongInputPhase3;
            else if (phase == 1)
                fail = ReactionLightGuidedDialogue.WrongTarget;
            else
                fail = ReactionLightGuidedDialogue.WrongInput;
            yield return Speak(fail);
            yield return new WaitForSeconds(retryDelay);
        }
    }

    public IEnumerator Speak(string line)
    {
        if (string.IsNullOrEmpty(line))
            yield break;

        SetTalkVisible(true);
        if (rivera != null)
            rivera.SetTalking(true);

        RiveraDialoguePager.BeginLine(talkText);
        AudioClip voice = ReactionLightGuidedVoices.ClipForLine(line);
        float voiceStart = Time.time;
        if (voice != null)
            ReactionLightGuidedVoices.Play(voice);

        if (talkText == null)
        {
            Debug.Log("[ReactionLightGuidedLesson] " + line);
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
}
