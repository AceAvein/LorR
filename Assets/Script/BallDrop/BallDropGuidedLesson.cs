using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Super-Guided Ball Drop lesson: Dr. Rivera Talk + gated catches before free practice.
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
        BallDropWalk.MovementLocked = false;
        StartCoroutine(SnapToCourtStance());
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    IEnumerator SnapToCourtStance()
    {
        yield return null;
        BallDropWalk walk = BallDropWalk.FindActive();
        if (walk != null)
        {
            walk.SnapToStanceAndLock();
            walk.SetWalkLocked(false);
        }
    }

    public void BeginFromStartButton()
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
                yield return Speak(beat.line);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (rivera != null)
            {
                rivera.Point();
                yield return new WaitForSeconds(0.45f);
                rivera.SetTalking(true);
            }

            yield return Speak(beat.line);
            yield return WaitForSuccessfulCatch(beat);
            if (BallDropGuidedMode.ActivePhase >= 3)
                yield return Speak(BallDropGuidedDialogue.CorrectType);
            else
                yield return Speak(BallDropGuidedDialogue.NiceCatch);
            if (rivera != null)
                rivera.Agree();
            yield return new WaitForSeconds(beat.waitAfter);
            if (rivera != null)
                rivera.SetTalking(true);
        }

        SetTalkVisible(false);
        if (rivera != null)
            rivera.PlayObserve();

        IsComplete = true;
        IsRunning = false;
        lessonRoutine = null;

        if (assign != null)
            assign.StartGuidedPracticeAfterLesson();
    }

    IEnumerator WaitForSuccessfulCatch(BallDropGuidedBeat beat)
    {
        const float retryDelay = 1.1f;
        while (true)
        {
            if (round == null || dropSystem == null)
                yield break;

            bool dual = BallDropGuidedMode.ActivePhase >= 4;
            BallDropDistractorPrompt prompt = dual ? BallDropDistractorPrompt.Ensure() : null;
            if (prompt != null)
                prompt.ArmTutorialPrompt();

            round.GuidedArmForTutorialDrop();
            GameObject spawned = dropSystem.SpawnTutorial(beat.ballKind, beat.action, beat.fallSpeed);
            if (spawned == null)
            {
                yield return Speak("I could not find a matching ball template. Check scene ball names.");
                yield break;
            }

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
            yield return new WaitForSeconds(retryDelay);
        }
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
            Debug.Log("[BallDropGuidedLesson] " + line);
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
}
