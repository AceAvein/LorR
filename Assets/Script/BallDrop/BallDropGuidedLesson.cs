using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Super-Guided Ball Drop: welcome → Grip gesture → Start → demo → catch → scene Results.
/// Never starts formal Simulation play.
/// </summary>
public class BallDropGuidedLesson : MonoBehaviour
{
    public static BallDropGuidedLesson Instance { get; private set; }

    public bool IsRunning { get; private set; }
    public bool IsComplete { get; private set; }

    BallAssignController assign;
    BallDropRound round;
    BallDropSystem dropSystem;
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
        if (!scene.IsValid() || !ModuleScenes.IsBallDrop(scene.name))
            return;
        if (!BallDropGuidedMode.IsActive)
            return;
        if (Object.FindAnyObjectByType<BallDropGuidedLesson>() != null)
            return;

        GameObject host = new GameObject("BallDropGuidedLesson");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<BallDropGuidedLesson>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        assign = Object.FindAnyObjectByType<BallAssignController>();
        round = Object.FindAnyObjectByType<BallDropRound>();
        dropSystem = Object.FindAnyObjectByType<BallDropSystem>();
        ResolveRiveraAndTalk();
        SetTalkVisible(false);
        BallDropWalk.MovementLocked = true;
        StartCoroutine(BootLesson());
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    IEnumerator BootLesson()
    {
        // Scene spawn / PlayerSpawnMarker is start — do not teleport.
        yield return null;
        GameObject circle = GameObject.Find("Dialogue circle");
        if (circle != null)
            circle.SetActive(false);
        round?.SetPressHereVisible(false);

        if (assign != null)
        {
            if (assign.objectiveScreen != null)
                assign.objectiveScreen.SetActive(false);
            if (assign.assignCanvas != null)
                assign.assignCanvas.SetActive(false);
            if (assign.handCanvas != null)
                assign.handCanvas.SetActive(false);
            if (assign.gameCanvas != null)
                assign.gameCanvas.SetActive(false);
        }

        ScreenHudFit hud = Object.FindFirstObjectByType<ScreenHudFit>(FindObjectsInactive.Include);
        if (hud != null)
            hud.HideGameplay();
        round?.HideWristHud();

        BallDropWalk walk = BallDropWalk.FindActive();
        if (walk != null)
            walk.SetWalkLocked(true);

        yield return StoryCutsceneDirector.WaitUntilFinished();
        if (walk != null)
            walk.SetWalkLocked(false);
        BallDropWalk.MovementLocked = false;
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
        if (assign == null)
            assign = Object.FindAnyObjectByType<BallAssignController>();
        if (round == null)
            round = Object.FindAnyObjectByType<BallDropRound>();
        if (dropSystem == null)
            dropSystem = Object.FindAnyObjectByType<BallDropSystem>();
        if (lessonRoutine != null)
            StopCoroutine(lessonRoutine);
        lessonRoutine = StartCoroutine(RunLesson());
    }

    IEnumerator RunLesson()
    {
        IsRunning = true;
        IsComplete = false;
        GuidedFlowAssist.Reset();
        int phase = BallDropGuidedMode.ActivePhase;
        BallDropGuidedBeat[] beats = BallDropGuidedBeats.ForPhase(phase);

        if (assign != null)
        {
            if (assign.objectiveScreen != null)
                assign.objectiveScreen.SetActive(false);
            if (assign.assignCanvas != null)
                assign.assignCanvas.SetActive(false);
            if (assign.handCanvas != null)
                assign.handCanvas.SetActive(false);
            if (assign.gameCanvas != null)
                assign.gameCanvas.SetActive(false);
        }

        if (round != null)
            round.BeginGuidedLessonShell(dropSystem);

        if (rivera != null)
        {
            rivera.PlayWelcome();
            yield return new WaitForSeconds(0.65f);
            rivera.SetTalking(true);
        }

        SetTalkVisible(true);

        for (int i = 0; i < beats.Length; i++)
        {
            BallDropGuidedBeat beat = beats[i];
            if (beat.kind == BallDropGuidedBeatKind.Talk)
            {
                if (beat.line == BallDropGuidedDialogue.TeachStartButton ||
                    beat.line == BallDropGuidedDialogue.PressStartNow)
                {
                    Transform startTalk = GuidedTeach.FindStartButton();
                    yield return GuidedTeach.WaitUntilReady(startTalk);
                    GuidedTeach.Highlight(startTalk);
                }

                yield return Speak(beat.line);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (beat.kind == BallDropGuidedBeatKind.WaitGesture)
            {
                GuidedTeach.HighlightHand();
                yield return Speak(beat.line);
                yield return WaitForControllerGesture(beat);
                GuidedTeach.Clear();
                if (rivera != null)
                    rivera.Agree();
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (beat.kind == BallDropGuidedBeatKind.WaitStartButton)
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

            if (beat.kind == BallDropGuidedBeatKind.HandDemo)
            {
                yield return Speak(BallDropGuidedDialogue.HandDemoWatch);
                if (rivera != null)
                {
                    rivera.Point();
                    yield return new WaitForSeconds(0.35f);
                }

                yield return BallDropIntroDirector.PlayGuidedCatchDemo(this, Speak);
                if (rivera != null)
                {
                    rivera.Agree();
                    rivera.SetTalking(true);
                }

                yield return Speak(BallDropGuidedDialogue.HandDemoDone);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            // PlayerCatch
            if (rivera != null)
            {
                rivera.Point();
                yield return new WaitForSeconds(0.4f);
                rivera.SetTalking(true);
            }

            Transform drop = dropSystem != null ? dropSystem.transform : GuidedTeach.FindNamed("BallDropSystem");
            yield return GuidedTeach.WaitUntilReady(drop);
            yield return Speak(beat.line);
            yield return WaitForSuccessfulCatch(beat);
            GuidedTeach.Clear();
            yield return Speak(BallDropGuidedDialogue.NiceCatch);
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

        GuidedFlowAssist.SaveGuidedCompletion(ProgressionConfig.BallDrop, phase);
        if (round != null)
            round.EndGuidedLessonShowResults();
    }

    IEnumerator WaitForStartButtonPress()
    {
        if (round == null)
            yield break;
        round.GuidedBeginAwaitStartButton();
        while (round.GuidedAwaitingStartButton)
            yield return null;
    }

    IEnumerator WaitForControllerGesture(BallDropGuidedBeat beat)
    {
        if (round == null)
            yield break;
        round.GuidedBeginAwaitGesture(beat.gestureNeed);
        while (round.GuidedAwaitingGesture)
            yield return null;
    }

    IEnumerator WaitForSuccessfulCatch(BallDropGuidedBeat beat)
    {
        const float retryDelay = 1.15f;
        while (true)
        {
            if (round == null)
                round = Object.FindFirstObjectByType<BallDropRound>(FindObjectsInactive.Include);
            if (dropSystem == null)
                dropSystem = Object.FindFirstObjectByType<BallDropSystem>(FindObjectsInactive.Include);
            if (assign == null)
                assign = Object.FindFirstObjectByType<BallAssignController>(FindObjectsInactive.Include);

            if (round == null || dropSystem == null)
            {
                yield return Speak("Ball Drop system is missing in this scene. Stay here — retrying.");
                yield return new WaitForSeconds(retryDelay);
                continue;
            }

            ClearLiveTutorialBalls();

            bool dual = BallDropGuidedMode.ActivePhase >= 4;
            BallDropDistractorPrompt prompt = dual ? BallDropDistractorPrompt.Ensure() : null;
            if (prompt != null)
                prompt.ArmTutorialPrompt();

            round.GuidedArmForTutorialDrop();
            GameObject spawned = dropSystem.SpawnTutorial(beat.ballKind, beat.action, beat.fallSpeed);
            if (spawned == null)
            {
                GuidedFlowAssist.NoteRetry();
                yield return Speak("I could not drop a ball yet. Check that Basketball or Volleyball is in the scene.");
                yield return new WaitForSeconds(retryDelay);
                continue; // Never proceed without a real catch.
            }

            GuidedTeach.Highlight(spawned.transform);
            while (round.GuidedAwaitingTutorialResult)
                yield return null;

            if (dual && prompt != null)
            {
                float waitPrompt = Time.time + 2.4f;
                while (prompt.Live && Time.time < waitPrompt)
                    yield return null;
            }

            bool catchOk = round.GuidedLastTutorialSuccess;
            bool promptOk = !dual || (prompt != null && prompt.LastHit);
            if (catchOk && promptOk)
            {
                if (dual)
                    yield return Speak(BallDropGuidedDialogue.BothTasks);
                yield break;
            }

            GuidedFlowAssist.NoteCorrection();
            GuidedFlowAssist.NoteRetry();
            ClearLiveTutorialBalls();

            string fail;
            if (dual && catchOk && !promptOk)
                fail = BallDropGuidedDialogue.MissedPrompt;
            else if (dual && !catchOk)
                fail = BallDropGuidedDialogue.MissBallWithPrompt;
            else if (beat.action == BallDropAction.Deflect || beat.action == BallDropAction.CatchTrigger)
                fail = BallDropGuidedDialogue.WrongType(beat.action);
            else
                fail = BallDropGuidedDialogue.MissNoGrip;
            yield return Speak(fail);
            yield return Speak(BallDropGuidedDialogue.CatchHerePrompt);
            yield return new WaitForSeconds(retryDelay);
        }
    }

    static void ClearLiveTutorialBalls()
    {
        DropBall[] balls = Object.FindObjectsByType<DropBall>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < balls.Length; i++)
        {
            if (balls[i] != null)
                Object.Destroy(balls[i].gameObject);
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
        AudioClip voice = BallDropGuidedVoices.ClipForLine(line);
        float voiceStart = Time.time;
        if (voice != null)
            BallDropGuidedVoices.Play(voice);

        if (talkText == null)
        {
            Debug.Log("[BallDropGuidedLesson] " + line);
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
