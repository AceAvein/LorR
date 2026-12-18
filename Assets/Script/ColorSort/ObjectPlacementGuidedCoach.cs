using System.Collections;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Guided-only coach for Object Placement on the shared Color Sort scene.
/// Separate from Unguided intro/cutscene; uses Phase I–IV rules via ObjectPlacementPhaseConfig.
/// Spawns the player at the station practice stand (not the Simulation lobby door).
/// </summary>
public class ObjectPlacementGuidedCoach : MonoBehaviour
{
    public static ObjectPlacementGuidedCoach Instance { get; private set; }

    ObjectPlacementStation station;
    float flashUntil;
    string lastHint;
    int phase;
    int wrongInputCount;
    int wrongBoxCount;
    int tooSlowCount;
    bool placedPlayer;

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
        if (Object.FindAnyObjectByType<ObjectPlacementGuidedCoach>() != null)
            return;
        if (Object.FindAnyObjectByType<ObjectPlacementStation>() == null)
            return;

        GameObject host = new GameObject("ObjectPlacementGuidedCoach");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ObjectPlacementGuidedCoach>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        phase = ObjectPlacementGuidedMode.ActivePhase;
        station = Object.FindAnyObjectByType<ObjectPlacementStation>();
        ColorSortWalk.MovementLocked = false;
        // Lesson owns welcome Talk UI; coach only assists after mistakes.
        // Do not teleport the player — keep scene spawn pose.
        if (station != null)
            station.SetScreenText("GUIDED");
        HideDialogueCircle();
        Debug.Log("[ObjectPlacementGuided] Phase " + phase + " coach ready (same scene).");
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    IEnumerator PlacePlayerAtPracticeStand()
    {
        // Wait a frame so ColorSortWalk / CharacterController bind on the XR Origin.
        yield return null;
        if (placedPlayer)
            yield break;

        Vector3 feet;
        Vector3 lookAt;
        if (!TryResolvePracticePose(out feet, out lookAt))
        {
            Debug.LogWarning("[ObjectPlacementGuided] Could not resolve practice stand pose.");
            yield break;
        }

        if (!TryTeleportXrOrigin(feet, lookAt))
        {
            // Retry once after walk component exists.
            yield return null;
            TryTeleportXrOrigin(feet, lookAt);
        }

        HideDialogueCircle();
        placedPlayer = true;
    }

    bool TryResolvePracticePose(out Vector3 feet, out Vector3 lookAt)
    {
        feet = Vector3.zero;
        lookAt = Vector3.forward;

        // Preferred: Dialogue circle — same arrival spot Unguided walks to before training.
        GameObject circle = GameObject.Find("Dialogue circle");
        if (circle == null)
        {
            // Include inactive in case something else hid it already.
            Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == "Dialogue circle")
                {
                    circle = all[i].gameObject;
                    break;
                }
            }
        }

        if (circle != null)
        {
            feet = circle.transform.position;
            lookAt = station != null
                ? (station.boxesRoot != null ? station.boxesRoot.position : station.transform.position)
                : feet + circle.transform.forward;
            return true;
        }

        if (station == null)
            return false;

        Transform anchor = station.startButton != null ? station.startButton : station.transform;
        Vector3 focus = station.boxesRoot != null ? station.boxesRoot.position : station.transform.position;
        Vector3 away = anchor.position - focus;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f)
            away = -station.transform.forward;
        away.Normalize();

        feet = anchor.position + away * 0.55f;
        feet.y = station.transform.position.y;
        lookAt = focus;
        return true;
    }

    static bool TryTeleportXrOrigin(Vector3 feetWorld, Vector3 lookAtWorld)
    {
        XROrigin xr = Object.FindFirstObjectByType<XROrigin>();
        if (xr == null)
            return false;

        Transform origin = xr.Origin != null ? xr.Origin.transform : xr.transform;
        Transform head = xr.Camera != null ? xr.Camera.transform : Camera.main != null ? Camera.main.transform : null;
        CharacterController character = origin.GetComponent<CharacterController>();
        if (character == null)
            character = origin.GetComponentInChildren<CharacterController>();

        bool hadCharacter = character != null && character.enabled;
        if (hadCharacter)
            character.enabled = false;

        Vector3 camOffset = Vector3.zero;
        if (head != null)
        {
            camOffset = head.position - origin.position;
            camOffset.y = 0f;
        }

        Vector3 target = feetWorld - camOffset;
        target.y = feetWorld.y;
        origin.position = target;

        Vector3 flatLook = lookAtWorld - feetWorld;
        flatLook.y = 0f;
        if (flatLook.sqrMagnitude > 0.01f)
        {
            float yaw = Quaternion.LookRotation(flatLook.normalized, Vector3.up).eulerAngles.y;
            if (head != null)
            {
                float headYaw = head.eulerAngles.y;
                float delta = Mathf.DeltaAngle(headYaw, yaw);
                origin.Rotate(0f, delta, 0f, Space.World);
            }
            else
            {
                origin.rotation = Quaternion.Euler(0f, yaw, 0f);
            }
        }

        if (hadCharacter)
            character.enabled = true;

        Debug.Log("[ObjectPlacementGuided] Player placed at practice stand " + feetWorld);
        return true;
    }

    static void HideDialogueCircle()
    {
        GameObject circle = GameObject.Find("Dialogue circle");
        if (circle == null)
            return;
        circle.SetActive(false);
    }

    void Update()
    {
        if (station == null)
            return;
        // Lesson owns the station screen / Talk UI during teaching beats.
        ObjectPlacementGuidedLesson lesson = ObjectPlacementGuidedLesson.Instance;
        if (lesson != null && lesson.IsRunning)
            return;
        if (Time.time > flashUntil || string.IsNullOrEmpty(lastHint))
            return;
        station.SetScreenText(lastHint);
    }

    public void OnPracticeStarted()
    {
        phase = ObjectPlacementGuidedMode.ActivePhase;
        wrongInputCount = 0;
        wrongBoxCount = 0;
        tooSlowCount = 0;
        ShowHint(ObjectPlacementGuidedDialogue.PracticePrompt(phase), 3.5f);
    }

    public void OnWrongInput()
    {
        wrongInputCount++;
        GuidedFlowAssist.NoteCorrection();
        string line = ObjectPlacementGuidedDialogue.WrongInput;
        if (phase == 2)
            line = ObjectPlacementGuidedDialogue.BothControls;
        else if (phase <= 1)
            line = ObjectPlacementGuidedDialogue.WrongInput;
        ShowHint(line, 2.2f);
    }

    public void OnWrongApproach()
    {
        GuidedFlowAssist.NoteCorrection();
        ShowHint(ObjectPlacementGuidedDialogue.WrongApproach, 2.2f);
    }

    public void OnTooSlow()
    {
        tooSlowCount++;
        GuidedFlowAssist.NoteCorrection();
        ShowHint(ObjectPlacementGuidedDialogue.TooSlow, 2.0f);
    }

    public void OnWrongBox(ObjectPlacementGroceryKind kind)
    {
        wrongBoxCount++;
        GuidedFlowAssist.NoteCorrection();
        ObjectPlacementSortBox.BoxId box = ObjectPlacementPhaseConfig.BoxForKind(kind);
        ShowHint(ObjectPlacementGuidedDialogue.WrongBox(ObjectPlacementGuidedDialogue.BoxColorName(box)), 2.4f);
    }

    public void OnBoxesMoved()
    {
        ShowHint(ObjectPlacementGuidedDialogue.BoxesMoved, 2.6f);
    }

    public void OnRoundComplete()
    {
        ShowHint(ObjectPlacementGuidedDialogue.Completion(phase), 3.0f);
    }

    public string BuildGuidanceSummary(float accuracy, int incorrect)
    {
        return ObjectPlacementGuidedDialogue.GuidanceSummary(phase, accuracy, incorrect);
    }

    public static void AppendGuidanceSummary(Transform panel, ColorSortReport report)
    {
        if (panel == null)
            return;

        ObjectPlacementGuidedCoach coach = Instance;
        string summary = coach != null
            ? coach.BuildGuidanceSummary(report.accuracy, report.incorrect)
            : ObjectPlacementGuidedDialogue.GuidanceSummary(
                ObjectPlacementGuidedMode.ActivePhase, report.accuracy, report.incorrect);

        // Extra caption under the standard metric rows.
        GameObject go = new GameObject("Value_GuidanceSummary");
        go.transform.SetParent(panel, false);
        RectTransform rect = go.AddComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.08f, 0.02f);
        rect.anchorMax = new Vector2(0.92f, 0.12f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        TextMeshProUGUI text = go.AddComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        if (text.font == null)
            text.font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        text.fontSize = 2.2f;
        text.fontStyle = FontStyles.Bold;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.1f, 0.25f, 0.35f, 1f);
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        text.text = summary;
    }

    void ShowHint(string message, float seconds)
    {
        lastHint = message;
        flashUntil = Time.time + Mathf.Max(0.5f, seconds);
        if (station != null)
            station.SetScreenText(message);
        ObjectPlacementGuidedVoices.PlayLine(message);
        Debug.Log("[ObjectPlacementGuided] " + message);
    }
}
