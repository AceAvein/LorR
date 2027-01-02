using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Super-Guided Object Placement Phase I: welcome → gestures → Start → visual demo
/// (sort + box delivery) → yellow + red place → player box delivery → Results.
/// Never starts Simulation practice. Dr stays put.
/// </summary>
public class ObjectPlacementGuidedLesson : MonoBehaviour
{
    public static ObjectPlacementGuidedLesson Instance { get; private set; }

    public bool IsRunning { get; private set; }
    public bool IsComplete { get; private set; }

    ObjectPlacementStation station;
    ObjectPlacementPhaseIRound phaseRound;
    DrRiveraAnimator rivera;
    Transform riveraRoot;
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
        if (!scene.IsValid() || !ModuleScenes.IsColorSort(scene.name))
            return;
        if (!ObjectPlacementGuidedMode.IsActive)
            return;
        if (Object.FindAnyObjectByType<ObjectPlacementGuidedLesson>() != null)
            return;
        if (Object.FindAnyObjectByType<ObjectPlacementStation>() == null)
            return;

        GameObject host = new GameObject("ObjectPlacementGuidedLesson");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ObjectPlacementGuidedLesson>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        station = Object.FindAnyObjectByType<ObjectPlacementStation>();
        phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();
        ResolveRiveraAndTalk();
        SetTalkVisible(false);
        ColorSortWalk.MovementLocked = true;
        StartCoroutine(BootLesson());
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    IEnumerator BootLesson()
    {
        yield return null;
        GameObject circle = GameObject.Find("Dialogue circle");
        if (circle != null)
            circle.SetActive(false);

        if (phaseRound != null)
            phaseRound.HideResultsScreen();
        phaseRound?.SetPressHereVisible(false);

        GameObject objective = GameObject.Find("ObjectiveScreen");
        if (objective != null)
            objective.SetActive(false);

        ScreenHudFit hud = Object.FindFirstObjectByType<ScreenHudFit>(FindObjectsInactive.Include);
        if (hud != null)
            hud.HideGameplay();

        ColorSortWalk.MovementLocked = true;
        yield return StoryCutsceneDirector.WaitUntilFinished();
        ColorSortWalk.MovementLocked = false;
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

        if (phaseRound == null)
            phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();
        if (station == null)
            station = Object.FindAnyObjectByType<ObjectPlacementStation>();

        if (lessonRoutine != null)
            StopCoroutine(lessonRoutine);
        lessonRoutine = StartCoroutine(RunLesson());
    }

    IEnumerator RunLesson()
    {
        IsRunning = true;
        IsComplete = false;
        GuidedFlowAssist.Reset();
        int phase = ObjectPlacementGuidedMode.ActivePhase;
        ObjectPlacementGuidedBeat[] beats = ObjectPlacementGuidedBeats.ForPhase(phase);

        if (phaseRound != null)
        {
            phaseRound.HideResultsScreen();
            phaseRound.BeginGuidedLessonShell();
        }

        GameObject objective = GameObject.Find("ObjectiveScreen");
        if (objective != null)
            objective.SetActive(false);

        // Keep Dr. at scene pose.
        if (rivera != null)
        {
            rivera.PlayWelcome();
            yield return new WaitForSeconds(0.65f);
            rivera.SetTalking(true);
        }

        SetTalkVisible(true);
        if (station != null)
            station.SetScreenText("GUIDED");

        for (int i = 0; i < beats.Length; i++)
        {
            ObjectPlacementGuidedBeat beat = beats[i];
            switch (beat.kind)
            {
                case ObjectPlacementGuidedBeatKind.Talk:
                    if (beat.line == ObjectPlacementGuidedDialogue.TeachStartButton ||
                        beat.line == ObjectPlacementGuidedDialogue.PressStartNow)
                    {
                        Transform startTalk = GuidedTeach.FindStartButton();
                        yield return GuidedTeach.WaitUntilReady(startTalk);
                        GuidedTeach.Highlight(startTalk);
                    }
                    else if (beat.line == ObjectPlacementGuidedDialogue.YourTurnBoxes)
                    {
                        Transform boxTalk = phaseRound != null ? phaseRound.GuidedDeliveryBox(0) : null;
                        yield return GuidedTeach.WaitUntilReady(boxTalk);
                        GuidedTeach.Highlight(boxTalk);
                    }

                    yield return Speak(beat.line);
                    yield return new WaitForSeconds(beat.waitAfter);
                    break;

                case ObjectPlacementGuidedBeatKind.WaitGesture:
                    GuidedTeach.HighlightHand();
                    yield return Speak(beat.line);
                    yield return WaitForControllerGesture(beat);
                    GuidedTeach.Clear();
                    if (rivera != null)
                        rivera.Agree();
                    yield return new WaitForSeconds(beat.waitAfter);
                    break;

                case ObjectPlacementGuidedBeatKind.WaitStartButton:
                    Transform startButton = GuidedTeach.FindStartButton();
                    yield return GuidedTeach.WaitUntilReady(startButton);
                    GuidedTeach.Highlight(startButton);
                    yield return WaitForStartButtonPress();
                    GuidedTeach.Clear();
                    if (rivera != null)
                        rivera.Agree();
                    yield return new WaitForSeconds(beat.waitAfter);
                    break;

                case ObjectPlacementGuidedBeatKind.HandDemo:
                    yield return Speak(ObjectPlacementGuidedDialogue.HandDemoWatch);
                    if (rivera != null)
                    {
                        rivera.Point();
                        yield return new WaitForSeconds(0.35f);
                        rivera.SetTalking(true);
                    }

                    ObjectPlacementGuidedDemo demo = ObjectPlacementGuidedDemo.Ensure(this);
                    SetTalkVisible(false);
                    if (demo != null)
                        yield return demo.PlaySortDemo();

                    // Explain box delivery BEFORE the crates move onto ConveyorLeft.
                    SetTalkVisible(true);
                    if (rivera != null)
                        rivera.SetTalking(true);
                    yield return Speak(ObjectPlacementGuidedDialogue.HandDemoBoxes);

                    SetTalkVisible(false);
                    if (demo != null)
                        yield return demo.PlayBoxDeliveryThenCleanup();

                    SetTalkVisible(true);
                    if (rivera != null)
                        rivera.SetTalking(true);
                    yield return Speak(ObjectPlacementGuidedDialogue.HandDemoDone);
                    if (rivera != null)
                        rivera.Agree();
                    yield return new WaitForSeconds(beat.waitAfter);
                    break;

                case ObjectPlacementGuidedBeatKind.PlayerBoxDelivery:
                    if (rivera != null)
                    {
                        rivera.Point();
                        yield return new WaitForSeconds(0.35f);
                        rivera.SetTalking(true);
                    }

                    Transform yellowBox = phaseRound != null ? phaseRound.GuidedDeliveryBox(0) : null;
                    Transform redBox = phaseRound != null ? phaseRound.GuidedDeliveryBox(1) : null;
                    yield return GuidedTeach.WaitUntilReady(yellowBox != null ? yellowBox : redBox);
                    GuidedTeach.Highlight(yellowBox, redBox);

                    if (phaseRound != null)
                    {
                        phaseRound.GuidedBeginAwaitBoxDelivery();
                        while (phaseRound.GuidedAwaitingBoxDelivery)
                            yield return null;
                    }

                    GuidedTeach.Clear();
                    if (rivera != null)
                        rivera.Agree();
                    yield return new WaitForSeconds(beat.waitAfter);
                    if (rivera != null)
                        rivera.SetTalking(true);
                    break;

                case ObjectPlacementGuidedBeatKind.EnsureConveyor:
                    // Legacy Phase II–IV: wait for world Start if belt not running.
                    Transform conveyorStart = GuidedTeach.FindStartButton();
                    yield return GuidedTeach.WaitUntilReady(conveyorStart);
                    GuidedTeach.Highlight(conveyorStart);
                    yield return Speak(beat.line);
                    if (phaseRound != null && !phaseRound.BeltIsRunning)
                    {
                        phaseRound.GuidedBeginAwaitStartButton();
                        while (phaseRound.GuidedAwaitingStartButton)
                            yield return null;
                    }

                    GuidedTeach.Clear();

                    yield return new WaitForSeconds(beat.waitAfter);
                    break;

                case ObjectPlacementGuidedBeatKind.PlayerPlace:
                    if (rivera != null)
                    {
                        rivera.Point();
                        yield return new WaitForSeconds(0.35f);
                        rivera.SetTalking(true);
                    }

                    Transform placeStation = station != null ? station.transform : null;
                    yield return GuidedTeach.WaitUntilReady(placeStation);
                    yield return Speak(beat.line);
                    yield return WaitForCorrectPlacement(beat.placeKind);
                    GuidedTeach.Clear();
                    yield return Speak(ObjectPlacementGuidedDialogue.NicePlace);
                    if (rivera != null)
                        rivera.Agree();
                    yield return new WaitForSeconds(beat.waitAfter);
                    if (rivera != null)
                        rivera.SetTalking(true);
                    break;
            }
        }

        GuidedTeach.Clear();
        SetTalkVisible(false);
        if (rivera != null)
            rivera.PlayObserve();

        IsComplete = true;
        IsRunning = false;
        lessonRoutine = null;

        GuidedFlowAssist.SaveGuidedCompletion(ProgressionConfig.ObjectPlacement, phase);
        if (phaseRound != null)
            phaseRound.EndGuidedLessonShowResults();
    }

    IEnumerator WaitForStartButtonPress()
    {
        if (phaseRound == null)
            yield break;
        phaseRound.GuidedBeginAwaitStartButton();
        while (phaseRound.GuidedAwaitingStartButton)
            yield return null;
    }

    IEnumerator WaitForControllerGesture(ObjectPlacementGuidedBeat beat)
    {
        if (phaseRound == null)
            yield break;
        phaseRound.GuidedBeginAwaitGesture(beat.gestureNeed);
        while (phaseRound.GuidedAwaitingGesture)
            yield return null;
    }

    IEnumerator WaitForCorrectPlacement(ObjectPlacementGroceryKind kind)
    {
        const float respawnDelay = 1.15f;
        while (true)
        {
            if (phaseRound == null)
            {
                phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();
                if (phaseRound == null)
                {
                    yield return Speak("Sorting system is missing. Stay here — retrying.");
                    yield return new WaitForSeconds(respawnDelay);
                    continue;
                }
            }

            // Tutorial items need the front belt running.
            if (!phaseRound.BeltIsRunning)
                phaseRound.GuidedEnsureConveyorRunning();

            phaseRound.GuidedSpawnTutorialItem(kind);

            float itemWaitUntil = Time.time + 2f;
            while (phaseRound.GuidedLiveItemTransform() == null && Time.time < itemWaitUntil)
                yield return null;

            Transform item = phaseRound.GuidedLiveItemTransform();
            Transform box = phaseRound.GuidedBoxForKind(kind);
            GuidedTeach.Highlight(item, box);

            while (phaseRound.GuidedHasUnresolvedTutorialItem)
                yield return null;

            if (phaseRound.GuidedLastTutorialCorrect)
                yield break;

            GuidedFlowAssist.NoteCorrection();
            GuidedFlowAssist.NoteRetry();
            yield return Speak(ObjectPlacementGuidedDialogue.WrongBox(
                ObjectPlacementGuidedDialogue.BoxColorName(ObjectPlacementPhaseConfig.BoxForKind(kind))));
            yield return Speak(ObjectPlacementGuidedDialogue.PlaceHerePrompt);
            yield return new WaitForSeconds(respawnDelay);
        }
    }

    public IEnumerator Speak(string line)
    {
        if (string.IsNullOrEmpty(line))
            yield break;

        SetTalkVisible(true);
        if (rivera != null)
            rivera.SetTalking(true);
        // Guided: Dr Talk only — do not mirror dialogue onto station ScreenCanvas.

        RiveraDialoguePager.BeginLine(talkText);
        AudioClip voice = ObjectPlacementGuidedVoices.ClipForLine(line);
        float voiceStart = Time.time;
        if (voice != null)
            ObjectPlacementGuidedVoices.Play(voice);

        if (talkText == null)
        {
            Debug.Log("[ObjectPlacementGuidedLesson] " + line);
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

        riveraRoot = riveraGo.transform;
        rivera = riveraGo.GetComponent<DrRiveraAnimator>();
        if (rivera == null)
            rivera = riveraGo.AddComponent<DrRiveraAnimator>();
        DrRiveraMotion.Ensure(riveraRoot);

        Transform talk = riveraRoot.Find("Talk");
        if (talk == null)
        {
            Transform[] all = riveraRoot.GetComponentsInChildren<Transform>(true);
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
        talkText.alignment = TextAlignmentOptions.TopLeft;
    }

    void SetTalkVisible(bool on)
    {
        if (talkCanvas != null)
            talkCanvas.SetActive(on);
        if (!on && talkText != null)
            talkText.text = string.Empty;
    }
}
