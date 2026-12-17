using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Super-Guided Reaction Light: Dr. Rivera Talk + gated flashes before free practice.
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
        ReactionLightWalk.MovementLocked = false;
        StartCoroutine(PlaceAtPracticeStand());
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    IEnumerator PlaceAtPracticeStand()
    {
        yield return null;
        GameObject circle = GameObject.Find("Dialogue circle");
        Vector3 feet;
        Vector3 lookAt;
        if (circle != null)
        {
            feet = circle.transform.position;
            lookAt = feet + Vector3.forward;
            ReactionLightBoard board = Object.FindFirstObjectByType<ReactionLightBoard>();
            if (board != null)
                lookAt = board.transform.position;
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
                yield return Speak(beat.line);
                yield return new WaitForSeconds(beat.waitAfter);
                continue;
            }

            if (rivera != null)
            {
                rivera.Point();
                yield return new WaitForSeconds(0.4f);
                rivera.SetTalking(true);
            }

            yield return Speak(beat.line);
            yield return WaitForSuccessfulFlash(beat);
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

        if (round != null)
            round.EndGuidedLessonAndStartPractice();
    }

    IEnumerator WaitForSuccessfulFlash(ReactionLightGuidedBeat beat)
    {
        const float retryDelay = 1.0f;
        while (true)
        {
            if (round == null)
                yield break;

            round.GuidedSpawnTutorialFlash(beat);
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

    IEnumerator Speak(string line)
    {
        if (string.IsNullOrEmpty(line))
            yield break;

        SetTalkVisible(true);
        if (rivera != null)
            rivera.SetTalking(true);

        if (talkText == null)
        {
            Debug.Log("[ReactionLightGuidedLesson] " + line);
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
