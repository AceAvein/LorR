using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Super-Guided Object Placement lesson: Dr. Rivera Talk UI + gated player turns
/// before the free practice set. Separate from Unguided intro/cutscene.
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
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    /// <summary>Called from PhaseIRound Start button in Guided mode.</summary>
    public void BeginFromStartButton()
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
        int phase = ObjectPlacementGuidedMode.ActivePhase;
        ObjectPlacementGuidedBeat[] beats = ObjectPlacementGuidedBeats.ForPhase(phase);

        if (phaseRound != null)
            phaseRound.BeginGuidedLessonShell();

        if (rivera != null)
        {
            rivera.PlayWelcome();
            yield return new WaitForSeconds(0.7f);
            rivera.SetTalking(true);
        }

        SetTalkVisible(true);
        if (station != null)
            station.SetScreenText("GUIDED PHASE " + phase);

        for (int i = 0; i < beats.Length; i++)
        {
            ObjectPlacementGuidedBeat beat = beats[i];
            switch (beat.kind)
            {
                case ObjectPlacementGuidedBeatKind.Talk:
                    yield return Speak(beat.line);
                    yield return new WaitForSeconds(beat.waitAfter);
                    break;

                case ObjectPlacementGuidedBeatKind.EnsureConveyor:
                    yield return Speak(beat.line);
                    if (station != null)
                        station.SetScreenText("PRESS GREEN START");
                    while (phaseRound != null && !phaseRound.BeltIsRunning)
                        yield return null;
                    if (station != null)
                        station.SetScreenText("CONVEYOR ON");
                    yield return new WaitForSeconds(beat.waitAfter);
                    break;

                case ObjectPlacementGuidedBeatKind.PlayerPlace:
                    if (rivera != null)
                    {
                        rivera.Point();
                        yield return new WaitForSeconds(0.55f);
                        rivera.SetTalking(true);
                    }

                    yield return Speak(beat.line);
                    if (station != null)
                        station.SetScreenText("YOUR TURN · " + ObjectPlacementPhaseConfig.InputHint(
                            ObjectPlacementPhaseConfig.ResolveInputMode(phase, beat.placeKind)));

                    yield return WaitForCorrectPlacement(beat.placeKind);
                    if (rivera != null)
                        rivera.Agree();
                    yield return new WaitForSeconds(beat.waitAfter);
                    if (rivera != null)
                        rivera.SetTalking(true);
                    break;
            }
        }

        yield return Speak(ObjectPlacementGuidedDialogue.Completion(phase).Replace(
            "Let's review your performance.",
            "Now try the full practice set. I will keep guiding you if you make mistakes."));

        SetTalkVisible(false);
        if (rivera != null)
            rivera.PlayObserve();

        IsComplete = true;
        IsRunning = false;
        lessonRoutine = null;

        if (phaseRound != null)
            phaseRound.EndGuidedLessonAndStartPractice();
    }

    IEnumerator WaitForCorrectPlacement(ObjectPlacementGroceryKind kind)
    {
        const float respawnDelay = 1.15f;
        while (true)
        {
            if (phaseRound == null)
                yield break;

            phaseRound.GuidedSpawnTutorialItem(kind);

            // Wait until player resolves the live tutorial item.
            while (phaseRound.GuidedHasUnresolvedTutorialItem)
            {
                // Keep Talk line visible while they work.
                yield return null;
            }

            if (phaseRound.GuidedLastTutorialCorrect)
                yield break;

            // Wrong placement — coach + respawn same teaching item.
            yield return Speak(ObjectPlacementGuidedDialogue.WrongBox(
                ObjectPlacementGuidedDialogue.BoxColorName(ObjectPlacementPhaseConfig.BoxForKind(kind))));
            if (ObjectPlacementGuidedCoach.Instance != null)
                ObjectPlacementGuidedCoach.Instance.OnWrongBox(kind);
            yield return new WaitForSeconds(respawnDelay);
        }
    }

    IEnumerator Speak(string line)
    {
        if (string.IsNullOrEmpty(line))
            yield break;

        SetTalkVisible(true);
        if (rivera != null)
            rivera.SetTalking(true);
        if (station != null)
            station.SetScreenText(TrimScreen(line));

        if (talkText == null)
        {
            Debug.Log("[ObjectPlacementGuidedLesson] " + line);
            yield return new WaitForSeconds(Mathf.Clamp(line.Length * 0.035f, 1.4f, 4.5f));
            yield break;
        }

        talkText.text = string.Empty;
        float charsPerSec = 42f;
        for (int i = 1; i <= line.Length; i++)
        {
            talkText.text = line.Substring(0, i);
            yield return new WaitForSeconds(1f / charsPerSec);
        }

        yield return new WaitForSeconds(Mathf.Clamp(line.Length * 0.018f, 0.7f, 2.2f));
    }

    static string TrimScreen(string line)
    {
        if (string.IsNullOrEmpty(line))
            return string.Empty;
        if (line.Length <= 48)
            return line.ToUpperInvariant();
        return line.Substring(0, 45).ToUpperInvariant() + "...";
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
        talkText = talk.GetComponentInChildren<TMP_Text>(true);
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
