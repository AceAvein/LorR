using System.Collections;
using System.Collections.Generic;
using TMPro;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.XR;
#endif

/// <summary>
/// Color Sort intro:
/// Story cutscene plays first, then Objective + Start.
/// Btn_Start → unlock walk → visible Dialogue pad → Rivera welcome
/// → arm training. Tutorial cinema is not the opening cutscene.
/// Phase I: Yellow/Red. Phase II–IV: prior boxes stay visible; demo highlights only the new color.
/// </summary>
[DefaultExecutionOrder(200)]
[DisallowMultipleComponent]
public class ObjectPlacementIntroDirector : MonoBehaviour
{
    const string WelcomeEnvironment =
        "Welcome to the Object Placement station. Pick up grocery items and put them in the matching colored boxes. Use your non-dominant hand.";

    const string WelcomeTraining =
        "Check the item and the box color. Pick up the item with your non-dominant hand, put it in the matching box, then let go.";

    static ObjectPlacementIntroDirector instance;
    static ObjectPlacementIntroDirector guidedCinema;
    public static bool GuidedCinemaBootstrap;

    public static bool HasCompleted { get; private set; }

    public static bool IsIntroPlaying()
    {
        return IsGuidedCinemaPlaying()
            || (instance != null && !HasCompleted && instance.startConsumed);
    }

    public static bool IsGuidedCinemaPlaying()
    {
        return guidedCinema != null && guidedCinema.cutsceneRunning;
    }

    public static bool TrySkipIntro()
    {
        if (TrySkipGuidedCinema())
            return true;
        if (!IsIntroPlaying())
            return false;
        instance.SkipIntro();
        return true;
    }

    public static bool TrySkipGuidedCinema()
    {
        if (!IsGuidedCinemaPlaying())
            return false;
        guidedCinema.SkipGuidedCinema();
        return true;
    }

    /// <summary>Guided: play the old Simulation tutorial cinema.</summary>
    public static IEnumerator PlayGuidedCinematicDemo(MonoBehaviour runner)
    {
        if (runner == null)
            yield break;
        if (LorRDevSettings.SkipCutscenesAndDialogue)
            yield break;

        GameObject host = null;
        try
        {
            GuidedCinemaBootstrap = true;
            host = new GameObject("ObjectPlacementGuidedCinema");
            Scene scene = runner.gameObject.scene;
            if (scene.IsValid())
                SceneManager.MoveGameObjectToScene(host, scene);

            ObjectPlacementIntroDirector demo = host.AddComponent<ObjectPlacementIntroDirector>();
            GuidedCinemaBootstrap = false;
            guidedCinema = demo;
            demo.guidedCinemaFinished = false;
            demo.StartCoroutine(demo.RunGuidedCinemaRoutine());
            while (demo != null && !demo.guidedCinemaFinished)
                yield return null;
        }
        finally
        {
            GuidedCinemaBootstrap = false;
            guidedCinema = null;
            if (host != null)
                Object.Destroy(host);
            ColorSortWalk.MovementLocked = false;
        }
    }

    [Header("Timing")]
    [SerializeField] float typeCharsPerSecond = 44f;
    [SerializeField] float pauseBetweenLines = 1.1f;
    [SerializeField] float greetHoldSeconds = 1.25f;
    [SerializeField] float fadeSeconds = 0.65f;
    [SerializeField] float beltRideSeconds = 2.4f;
    [SerializeField] float toBoxSeconds = 1.15f;
    [Tooltip("Inset from BeltSurface outgoing end (mesh-local units). Keep small so items reach near the end.")]
    [SerializeField] float demoBeltStopPullback = 0.08f;
    [Tooltip("How far yellow/red ride toward ExitTunnel. Keep short enough to despawn at the mouth, not through the housing.")]
    [SerializeField] float demoBoxRideDistance = 1.25f;
    [SerializeField] float beatPause = 2.0f;
    [SerializeField] float camBlendSeconds = 1.1f;
    [SerializeField] float talkFontSize = 0.55f;
    [SerializeField] float pageHoldSeconds = 1.35f;
    [SerializeField] float guideFontSize = 32f;

    [Header("Cutscene Dialogue UI (Screen Space)")]
    [Tooltip("Lower-middle band. Raise Min/Max Y to move subtitles higher in VR FOV.")]
    [SerializeField] float guideAnchorMinX = 0.06f;
    [SerializeField] float guideAnchorMaxX = 0.94f;
    [SerializeField] float guideAnchorMinY = 0.16f;
    [SerializeField] float guideAnchorMaxY = 0.32f;

    [Header("Cinema Shot Blends")]
    [Tooltip("If true, cutscene stays on Shot_Conveyor only (no multi-angle blends — less VR nausea).")]
    [SerializeField] bool useOnlyConveyorShot = true;
    [SerializeField] float shotBlendSeconds = 1.2f;
    [SerializeField] float cinemaFov = 55f;
    [SerializeField] CinemaShotTuning wideShot = new CinemaShotTuning
    {
        distance = 3.1f, height = 1.85f, lateral = 0.95f, lookHeight = 0.35f
    };
    [SerializeField] CinemaShotTuning boxCloseUp = new CinemaShotTuning
    {
        distance = 1.55f, height = 1.25f, lateral = 0.35f, lookHeight = 0.18f
    };
    [SerializeField] CinemaShotTuning conveyorShot = new CinemaShotTuning
    {
        distance = 2.0f, height = 1.45f, lateral = -0.55f, lookHeight = 0.12f
    };
    [SerializeField] CinemaShotTuning itemPickupShot = new CinemaShotTuning
    {
        distance = 1.25f, height = 1.15f, lateral = 0.25f, lookHeight = 0.05f
    };
    [SerializeField] CinemaShotTuning itemPlaceShot = new CinemaShotTuning
    {
        distance = 1.35f, height = 1.2f, lateral = 0.4f, lookHeight = 0.12f
    };
    [SerializeField] CinemaShotTuning finalBoxPlaceShot = new CinemaShotTuning
    {
        distance = 1.9f, height = 1.5f, lateral = 0.15f, lookHeight = 0.15f
    };
    [SerializeField] CinemaShotTuning finalWideShot = new CinemaShotTuning
    {
        distance = 3.0f, height = 1.8f, lateral = 0.75f, lookHeight = 0.3f
    };

    [System.Serializable]
    public struct CinemaShotTuning
    {
        [Tooltip("Distance back from focus along the preferred view direction.")]
        public float distance;
        [Tooltip("Camera height above focus.")]
        public float height;
        [Tooltip("Side offset (positive = right of view).")]
        public float lateral;
        [Tooltip("Look-at height offset above focus.")]
        public float lookHeight;
    }

    ObjectPlacementStation station;
    ObjectPlacementConveyorController conveyor;
    ObjectPlacementPhaseIRound phaseRound;
    ObjectPlacementIntroSceneSetup sceneSetup;
    DrRiveraAnimator rivera;
    Transform riveraRoot;
    XROrigin xrOrigin;
    Camera hmdCamera;
    GameObject objectiveScreen;
    GameObject talkCanvas;
    TMP_Text talkText;
    GameObject dialogueZone;
    GameObject dialoguePadVisual;

    Image fadeImage;
    Image letterboxTop;
    Image letterboxBottom;
    Image vignetteImage;
    Image guidePlate;
    TMP_Text guideText;
    Canvas effectsCanvas;
    CapsuleCollider dialoguePadCollider;

    Camera cinemaCam;
    Transform cinemaRig;
    readonly List<Behaviour> disabledPoseDrivers = new List<Behaviour>();
    readonly List<Renderer> highlightRenderers = new List<Renderer>();
    readonly List<Color> highlightRestore = new List<Color>();
    readonly List<Color> highlightRestoreEmission = new List<Color>();
    readonly List<bool> highlightHadEmission = new List<bool>();

    Vector3 riveraSavedPos;
    Quaternion riveraSavedRot;
    bool riveraPoseSaved;
    Vector3 camSavedWorldPos;
    Quaternion camSavedWorldRot;
    float camSavedFov;
    bool camPoseSaved;
    bool cinemaActive;

    bool startConsumed;
    bool dialogueStarted;
    bool cutsceneRunning;
    bool guidedCinemaOnly;
    bool guidedCinemaFinished;
    BoxAnimState pendingYellowRestore;
    BoxAnimState pendingRedRestore;
    BoxAnimState pendingFocusRestore;
    Transform pendingFocusBox;
    bool hasPendingBoxRestore;
    readonly List<GameObject> demoPlacedProps = new List<GameObject>();
    int demoFruitInBox;
    int demoVegInBox;
    int demoFocusInBox;
    readonly List<Transform> introHiddenBoxes = new List<Transform>();
    Transform introYellowBox;
    Transform introRedBox;
    Transform introBlueBox;
    Transform introGreenBox;
    Transform introBrownBox;

    struct DemoBeat
    {
        public string id;
        public ObjectPlacementGroceryKind kind;
        public string guide;
        public string tip;
    }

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
        // Guided runs on the same Color Sort scene with ObjectPlacementGuidedCoach (no Rivera intro).
        if (!scene.IsValid() || !ModuleScenes.IsColorSort(scene.name))
            return;
        if (ModuleScenes.IsGuided(scene.name) || ObjectPlacementGuidedMode.IsActive)
            return;
        if (Object.FindAnyObjectByType<ObjectPlacementStation>() == null)
            return;
        if (Object.FindAnyObjectByType<ObjectPlacementIntroDirector>() != null)
            return;

        if (LorRDevSettings.SkipCutscenesAndDialogue)
        {
            ApplyDevSkipUnlock();
            return;
        }

        HasCompleted = false;
        GameObject host = new GameObject("ObjectPlacementIntroDirector");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ObjectPlacementIntroDirector>();
    }

    /// <summary>Dev Stage ON: no Rivera / dialogue / cutscene — unlock walk and arm training start.</summary>
    static void ApplyDevSkipUnlock()
    {
        HasCompleted = true;
        ColorSortWalk.MovementLocked = false;
        GameObject objective = GameObject.Find("ObjectiveScreen");
        // Keep Objective Start so Phase I can still press Start → countdown.
        if (objective != null)
            objective.SetActive(true);
        Debug.Log("[ObjectPlacementIntro] Dev Stage — skipped cutscene/dialogue.");
    }

    public static bool TryConsumeStartButton()
    {
        if (HasCompleted || instance == null)
            return false;
        return instance.HandleStartPressed();
    }

    void Awake()
    {
        if (GuidedCinemaBootstrap)
        {
            GuidedCinemaBootstrap = false;
            guidedCinemaOnly = true;
            station = Object.FindAnyObjectByType<ObjectPlacementStation>();
            if (station != null)
            {
                conveyor = station.GetComponent<ObjectPlacementConveyorController>();
                ObjectPlacementRubberFlap.WireStationFlaps(station);
            }
            phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();
            sceneSetup = Object.FindAnyObjectByType<ObjectPlacementIntroSceneSetup>();
            xrOrigin = Object.FindFirstObjectByType<XROrigin>();
            hmdCamera = xrOrigin != null && xrOrigin.Camera != null ? xrOrigin.Camera : Camera.main;
            ResolveRivera();
            ResolveTalkUi();
            ObjectPlacementItemLibrary.EnsureLoaded();
            EnsureEffectsUi();
            EnsureCinemaCamera();
            SetTalkVisible(false);
            return;
        }

        instance = this;
        HasCompleted = false;
        ColorSortWalk.MovementLocked = true;

        station = Object.FindAnyObjectByType<ObjectPlacementStation>();
        if (station != null)
        {
            conveyor = station.GetComponent<ObjectPlacementConveyorController>();
            ObjectPlacementRubberFlap.WireStationFlaps(station);
        }
        phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();
        sceneSetup = Object.FindAnyObjectByType<ObjectPlacementIntroSceneSetup>();
        objectiveScreen = GameObject.Find("ObjectiveScreen");
        xrOrigin = Object.FindFirstObjectByType<XROrigin>();
        hmdCamera = xrOrigin != null && xrOrigin.Camera != null ? xrOrigin.Camera : Camera.main;

        ResolveRivera();
        ResolveTalkUi();
        ObjectPlacementItemLibrary.EnsureLoaded();
        SetupDialoguePad();
        EnsureEffectsUi();
        EnsureCinemaCamera();
        SetTalkVisible(false);
        // Circle only after Btn_Start unlocks walk.
        SetPadVisible(false);
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
        if (guidedCinema == this)
            guidedCinema = null;
        if (guidedCinemaOnly)
            EndCinemaView();
        RestorePoseDrivers();
        RestoreHighlights();
        RestoreIntroHiddenBoxes();
        if (conveyor != null)
            conveyor.ResetLeftBeltDirection();
        ClearDemoPlacedProps();
    }

    bool HandleStartPressed()
    {
        if (!StoryCutsceneDirector.CanPressStart())
            return false;
        if (startConsumed || HasCompleted)
            return false;

        startConsumed = true;
        if (objectiveScreen != null)
            objectiveScreen.SetActive(false);

        ColorSortWalk.MovementLocked = false;
        if (station != null)
            station.SetScreenText("STEP ON THE CIRCLE");
        if (rivera != null)
            rivera.Wave();
        SetPadVisible(true);
        return true;
    }

    void ResolveRivera()
    {
        GameObject riveraGo = GameObject.Find("Dr. Rivera");
        if (riveraGo == null)
            return;
        riveraRoot = riveraGo.transform;
        rivera = riveraGo.GetComponent<DrRiveraAnimator>();
        if (rivera == null)
            rivera = riveraGo.AddComponent<DrRiveraAnimator>();
        DrRiveraMotion.Ensure(riveraRoot);
        Animator anim = riveraGo.GetComponent<Animator>();
        if (anim != null)
            anim.applyRootMotion = false;
    }

    void ResolveTalkUi()
    {
        if (riveraRoot == null)
            return;
        Transform talk = riveraRoot.Find("Talk");
        if (talk == null)
        {
            foreach (Transform t in riveraRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Talk")
                {
                    talk = t;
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

        // Fit Text (TMP) inside its parent Image panel (scene: Talk/Image/Text (TMP)).
        RectTransform textRt = talkText.rectTransform;
        RectTransform panelRt = textRt.parent as RectTransform;
        if (panelRt != null)
        {
            textRt.anchorMin = new Vector2(0.06f, 0.08f);
            textRt.anchorMax = new Vector2(0.94f, 0.92f);
            textRt.pivot = new Vector2(0.5f, 0.5f);
            textRt.anchoredPosition = Vector2.zero;
            textRt.sizeDelta = Vector2.zero;
            textRt.offsetMin = new Vector2(0.12f, 0.12f);
            textRt.offsetMax = new Vector2(-0.12f, -0.12f);
        }

        talkText.text = string.Empty;
        talkText.alignment = TextAlignmentOptions.TopLeft;
        talkText.textWrappingMode = TextWrappingModes.Normal;
        talkText.overflowMode = TextOverflowModes.Truncate;
        // Fixed readable size — pagination handles overflow (no auto-shrink).
        talkText.enableAutoSizing = false;
        float fixedSize = talkFontSize > 0.05f ? talkFontSize : 0.55f;
        if (talkText.fontSize > 0.2f && talkText.fontSize < 1.2f)
            fixedSize = talkText.fontSize;
        talkFontSize = fixedSize;
        talkText.fontSize = fixedSize;
        talkText.fontSizeMin = fixedSize;
        talkText.fontSizeMax = fixedSize;
        talkText.margin = Vector4.zero;
    }

    void SetupDialoguePad()
    {
        // ONLY the scene hierarchy object "Dialogue circle" — never invent "Dialogue".
        dialogueZone = GameObject.Find("Dialogue circle");
        if (dialogueZone == null)
        {
            Debug.LogError("ObjectPlacementIntroDirector: required scene object 'Dialogue circle' was not found.");
            return;
        }

        // Clean leftovers from older runtime builds (do not keep alternate trigger systems).
        Transform leftoverProbe = dialogueZone.transform.Find("IntroTrigger");
        if (leftoverProbe != null)
            Destroy(leftoverProbe.gameObject);
        Transform leftoverVisual = dialogueZone.transform.Find("DialoguePadVisual");
        if (leftoverVisual != null)
            Destroy(leftoverVisual.gameObject);
        Transform leftoverLabel = dialogueZone.transform.Find("PadLabel");
        if (leftoverLabel != null)
            Destroy(leftoverLabel.gameObject);

        // Keep authored flat-cylinder transform/mesh from Color Sort.unity.
        MeshRenderer circleMr = dialogueZone.GetComponent<MeshRenderer>();
        if (circleMr != null)
        {
            circleMr.enabled = true;
            circleMr.sharedMaterial = MakePadMaterial();
        }
        dialoguePadVisual = dialogueZone;

        // Reuse the existing CapsuleCollider on Dialogue circle; compensate flat Y scale
        // so world size is walkable (~0.45m radius, ~2m tall).
        CapsuleCollider capsule = dialogueZone.GetComponent<CapsuleCollider>();
        if (capsule == null)
            capsule = dialogueZone.AddComponent<CapsuleCollider>();
        dialoguePadCollider = capsule;

        Vector3 ls = dialogueZone.transform.lossyScale;
        float sx = Mathf.Max(0.01f, Mathf.Abs(ls.x));
        float sy = Mathf.Max(0.01f, Mathf.Abs(ls.y));
        capsule.isTrigger = true;
        capsule.direction = 1;
        capsule.radius = 0.45f / sx;
        capsule.height = 2.0f / sy;
        capsule.center = new Vector3(0f, 1.0f / sy, 0f);
        // Disabled until Btn_Start — prevents load-time / early triggers.
        capsule.enabled = false;

        ObjectPlacementDialogueTrigger trigger = dialogueZone.GetComponent<ObjectPlacementDialogueTrigger>();
        if (trigger == null)
            trigger = dialogueZone.AddComponent<ObjectPlacementDialogueTrigger>();
        trigger.Bind(this);

        if (dialogueZone.GetComponent<ObjectPlacementDialoguePadPulse>() == null)
            dialogueZone.AddComponent<ObjectPlacementDialoguePadPulse>();

        // Hidden until Start unlocks walk.
        dialogueZone.SetActive(false);
    }

    static Material MakePadMaterial()
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        Material mat = new Material(shader);
        Color c = new Color(0.15f, 0.85f, 1f, 0.85f);
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", c);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", c);
        if (mat.HasProperty("_EmissionColor"))
        {
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", c * 1.8f);
        }
        return mat;
    }

    void EnsureEffectsUi()
    {
        if (hmdCamera == null)
            hmdCamera = Camera.main;
        if (hmdCamera == null)
            return;

        // Prefer scene-authored canvas from IntroCutsceneControls.
        GameObject canvasGo = null;
        if (sceneSetup != null && sceneSetup.effectsCanvas != null)
            canvasGo = sceneSetup.effectsCanvas.gameObject;
        if (canvasGo == null)
            canvasGo = GameObject.Find("IntroEffectsCanvas");
        if (canvasGo == null)
        {
            Transform underCam = hmdCamera.transform.Find("IntroEffectsCanvas");
            if (underCam != null)
                canvasGo = underCam.gameObject;
        }

        if (canvasGo == null)
        {
            canvasGo = new GameObject("IntroEffectsCanvas");
            fadeImage = MakeFullImage(canvasGo.transform, "Fade", new Color(0f, 0f, 0f, 0f), 0);
            vignetteImage = MakeFullImage(canvasGo.transform, "Vignette", new Color(0f, 0f, 0f, 0f), 1);
            letterboxTop = MakeBar(canvasGo.transform, "LetterboxTop", true);
            letterboxBottom = MakeBar(canvasGo.transform, "LetterboxBottom", false);
        }

        // Keep scene parenting under IntroCutsceneControls; only detach if stuck under HMD.
        if (canvasGo.transform.parent != null &&
            canvasGo.transform.parent.GetComponent<Camera>() != null)
            canvasGo.transform.SetParent(null, false);

        effectsCanvas = canvasGo.GetComponent<Canvas>();
        if (effectsCanvas == null)
            effectsCanvas = canvasGo.AddComponent<Canvas>();

        effectsCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        effectsCanvas.worldCamera = hmdCamera;
        effectsCanvas.planeDistance = 0.45f;
        effectsCanvas.overrideSorting = true;
        effectsCanvas.sortingOrder = 5000;
        effectsCanvas.enabled = true;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        // iPad mini 4 landscape reference; MatchWidthOrHeight keeps VR + simulator readable.
        scaler.referenceResolution = new Vector2(2048f, 1536f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 0.5f;
        scaler.referencePixelsPerUnit = 100f;

        if (canvasGo.GetComponent<CanvasGroup>() == null)
        {
            CanvasGroup cg = canvasGo.AddComponent<CanvasGroup>();
            cg.alpha = 1f;
            cg.interactable = false;
            cg.blocksRaycasts = false;
        }
        else
        {
            CanvasGroup cg = canvasGo.GetComponent<CanvasGroup>();
            cg.alpha = 1f;
        }

        RectTransform canvasRt = canvasGo.GetComponent<RectTransform>();
        if (canvasRt == null)
            canvasRt = canvasGo.AddComponent<RectTransform>();
        canvasRt.localScale = Vector3.one;
        canvasRt.localRotation = Quaternion.identity;
        canvasRt.anchorMin = Vector2.zero;
        canvasRt.anchorMax = Vector2.one;
        canvasRt.pivot = new Vector2(0.5f, 0.5f);
        canvasRt.offsetMin = Vector2.zero;
        canvasRt.offsetMax = Vector2.zero;

        if (fadeImage == null)
            fadeImage = canvasGo.transform.Find("Fade")?.GetComponent<Image>();
        if (vignetteImage == null)
            vignetteImage = canvasGo.transform.Find("Vignette")?.GetComponent<Image>();
        if (letterboxTop == null)
            letterboxTop = canvasGo.transform.Find("LetterboxTop")?.GetComponent<Image>();
        if (letterboxBottom == null)
            letterboxBottom = canvasGo.transform.Find("LetterboxBottom")?.GetComponent<Image>();

        if (fadeImage == null)
            fadeImage = MakeFullImage(canvasGo.transform, "Fade", new Color(0f, 0f, 0f, 0f), 0);
        if (vignetteImage == null)
            vignetteImage = MakeFullImage(canvasGo.transform, "Vignette", new Color(0f, 0f, 0f, 0f), 1);
        if (letterboxTop == null)
            letterboxTop = MakeBar(canvasGo.transform, "LetterboxTop", true);
        if (letterboxBottom == null)
            letterboxBottom = MakeBar(canvasGo.transform, "LetterboxBottom", false);

        // Prefer scene-authored GuidePanel (user-adjustable). Never destroy scene layout.
        bool usedSceneGuide = false;
        if (sceneSetup != null && sceneSetup.guidePanel != null)
        {
            guidePlate = sceneSetup.guidePlate != null
                ? sceneSetup.guidePlate
                : sceneSetup.guidePanel.GetComponent<Image>();
            guideText = sceneSetup.guideText != null
                ? sceneSetup.guideText
                : sceneSetup.guidePanel.GetComponentInChildren<TMP_Text>(true);
            usedSceneGuide = guideText != null;
        }

        if (!usedSceneGuide)
        {
            Transform existingGuide = canvasGo.transform.Find("GuidePanel");
            if (existingGuide != null)
            {
                guidePlate = existingGuide.GetComponent<Image>();
                guideText = existingGuide.GetComponentInChildren<TMP_Text>(true);
                usedSceneGuide = guideText != null;
            }
        }

        if (!usedSceneGuide)
        {
            GameObject panel = new GameObject("GuidePanel");
            panel.transform.SetParent(canvasGo.transform, false);
            RectTransform prt = panel.AddComponent<RectTransform>();
            float minY = Mathf.Clamp(guideAnchorMinY, 0.02f, 0.7f);
            float maxY = Mathf.Clamp(guideAnchorMaxY, minY + 0.08f, 0.85f);
            float minX = Mathf.Clamp01(guideAnchorMinX);
            float maxX = Mathf.Clamp(guideAnchorMaxX, minX + 0.1f, 1f);
            prt.anchorMin = new Vector2(minX, minY);
            prt.anchorMax = new Vector2(maxX, maxY);
            prt.pivot = new Vector2(0.5f, 0.5f);
            prt.offsetMin = Vector2.zero;
            prt.offsetMax = Vector2.zero;
            guidePlate = panel.AddComponent<Image>();
            guidePlate.color = new Color(0f, 0f, 0f, 0.78f);
            guidePlate.raycastTarget = false;

            GameObject guideGo = new GameObject("GuideText");
            guideGo.transform.SetParent(panel.transform, false);
            RectTransform grt = guideGo.AddComponent<RectTransform>();
            grt.anchorMin = Vector2.zero;
            grt.anchorMax = Vector2.one;
            grt.offsetMin = new Vector2(18f, 10f);
            grt.offsetMax = new Vector2(-18f, -10f);
            guideText = guideGo.AddComponent<TextMeshProUGUI>();
        }

        if (guideText != null)
        {
            guideText.alignment = TextAlignmentOptions.Center;
            guideText.enableAutoSizing = false;
            guideText.fontSize = guideFontSize;
            guideText.color = Color.white;
            guideText.alpha = 1f;
            guideText.text = string.Empty;
            guideText.textWrappingMode = TextWrappingModes.Normal;
            guideText.overflowMode = TextOverflowModes.Truncate;
            guideText.fontStyle = FontStyles.Bold;
            guideText.outlineWidth = 0.2f;
            guideText.outlineColor = new Color(0f, 0f, 0f, 0.95f);
        }

        if (letterboxTop != null)
        {
            RectTransform trt = letterboxTop.rectTransform;
            trt.anchorMin = new Vector2(0f, 0.90f);
            trt.anchorMax = new Vector2(1f, 1f);
            trt.offsetMin = Vector2.zero;
            trt.offsetMax = Vector2.zero;
        }
        if (letterboxBottom != null)
        {
            RectTransform brt = letterboxBottom.rectTransform;
            brt.anchorMin = new Vector2(0f, 0f);
            brt.anchorMax = new Vector2(1f, 0.035f);
            brt.offsetMin = Vector2.zero;
            brt.offsetMax = Vector2.zero;
        }

        canvasGo.SetActive(true);
        SetLetterbox(0f);
        SetGuide(string.Empty);
    }

    static Image MakeFullImage(Transform parent, string name, Color color, int sibling)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.SetSiblingIndex(sibling);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    static Image MakeBar(Transform parent, string name, bool top)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        if (top)
        {
            rt.anchorMin = new Vector2(0f, 0.88f);
            rt.anchorMax = new Vector2(1f, 1f);
        }
        else
        {
            rt.anchorMin = new Vector2(0f, 0f);
            rt.anchorMax = new Vector2(1f, 0.12f);
        }
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = go.AddComponent<Image>();
        img.color = new Color(0f, 0f, 0f, 0f);
        img.raycastTarget = false;
        return img;
    }

    void EnsureCinemaCamera()
    {
        GameObject existing = GameObject.Find("IntroCinemaRig");
        if (existing != null)
        {
            cinemaRig = existing.transform;
            cinemaCam = existing.GetComponentInChildren<Camera>(true);
            if (cinemaCam != null)
                cinemaCam.enabled = false;
            return;
        }

        GameObject rig = new GameObject("IntroCinemaRig");
        cinemaRig = rig.transform;
        GameObject camGo = new GameObject("IntroCinemaCamera");
        camGo.transform.SetParent(rig.transform, false);
        cinemaCam = camGo.AddComponent<Camera>();
        cinemaCam.enabled = false;
        cinemaCam.nearClipPlane = 0.05f;
        cinemaCam.farClipPlane = 80f;
        cinemaCam.fieldOfView = cinemaFov > 10f ? cinemaFov : 55f;
        if (hmdCamera != null)
        {
            cinemaCam.clearFlags = hmdCamera.clearFlags;
            cinemaCam.backgroundColor = hmdCamera.backgroundColor;
            cinemaCam.cullingMask = hmdCamera.cullingMask;
            if (hmdCamera.nearClipPlane > 0.01f)
                cinemaCam.nearClipPlane = Mathf.Min(cinemaCam.nearClipPlane, hmdCamera.nearClipPlane);
        }
        AudioListener listener = camGo.GetComponent<AudioListener>();
        if (listener != null)
            Destroy(listener);
    }

    public void OnPlayerEnteredDialogue()
    {
        if (!startConsumed || dialogueStarted || HasCompleted || cutsceneRunning)
            return;

        dialogueStarted = true;
        ColorSortWalk.MovementLocked = true;
        // Circle was stepped on — remove it (visual + trigger).
        ConsumeDialoguePad();
        StartCoroutine(WelcomeThenCutscene());
    }

    void ConsumeDialoguePad()
    {
        if (dialoguePadCollider != null)
            dialoguePadCollider.enabled = false;

        // Hide the scene Dialogue circle entirely after step-on.
        if (dialogueZone != null)
        {
            ObjectPlacementDialoguePadPulse pulse = dialogueZone.GetComponent<ObjectPlacementDialoguePadPulse>();
            if (pulse != null)
                pulse.enabled = false;
            dialogueZone.SetActive(false);
        }
        else if (dialoguePadVisual != null)
        {
            dialoguePadVisual.SetActive(false);
        }
    }

    IEnumerator WelcomeThenCutscene()
    {
        if (rivera != null)
        {
            rivera.ReturnToIdle();
            rivera.Greet();
            yield return new WaitForSeconds(greetHoldSeconds);
            rivera.SetTalking(true);
        }

        SetTalkVisible(true);
        int phase = ObjectPlacementPhaseConfig.ActivePhase;
        yield return TypeLine(RiveraDialoguePager.WithPhase(WelcomeEnvironment, phase));
        yield return RiveraDialoguePager.WaitSkippable(pauseBetweenLines);
        yield return TypeLine(RiveraDialoguePager.WithPhase(WelcomeTraining, phase));
        yield return RiveraDialoguePager.WaitSkippable(pauseBetweenLines);

        if (rivera != null)
        {
            rivera.ReturnToIdle();
            rivera.PlayObserve();
        }

        SetTalkVisible(true);
        if (rivera != null)
            rivera.SetTalking(true);
        yield return TypeLine("Your turn. Walk to the station and press the green Start button when you are ready.");
        yield return new WaitForSeconds(1.1f);

        SetTalkVisible(false);
        if (talkText != null)
            talkText.text = string.Empty;

        HasCompleted = true;
        ColorSortWalk.MovementLocked = false;
        SetPadVisible(false);

        if (phaseRound == null)
            phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();
        if (phaseRound != null)
            phaseRound.ArmTrainingAfterIntro();
        else if (station != null)
            station.SetScreenText("PRESS START");
    }

    void SkipIntro()
    {
        if (HasCompleted)
            return;

        StopAllCoroutines();
        cutsceneRunning = false;
        dialogueStarted = true;
        startConsumed = true;

        if (objectiveScreen != null)
            objectiveScreen.SetActive(false);

        ConsumeDialoguePad();
        SetTalkVisible(false);
        if (talkText != null)
            talkText.text = string.Empty;
        ClearGuide();
        SetLetterbox(0f);
        if (fadeImage != null)
        {
            Color fade = fadeImage.color;
            fade.a = 0f;
            fadeImage.color = fade;
        }

        ClearDemoPlacedProps();
        if (hasPendingBoxRestore)
        {
            RestoreBoxState(station != null ? station.yellowBox : null, pendingYellowRestore);
            RestoreBoxState(station != null ? station.redBox : null, pendingRedRestore);
            if (pendingFocusBox != null)
                RestoreBoxState(pendingFocusBox, pendingFocusRestore);
            hasPendingBoxRestore = false;
            pendingFocusBox = null;
        }

        RestoreIntroHiddenBoxes();
        if (conveyor != null)
            conveyor.ResetLeftBeltDirection();

        EndCinemaView();
        if (riveraPoseSaved)
            RestoreRivera();
        RestoreHighlights();
        if (rivera != null)
        {
            rivera.ReturnToIdle();
            rivera.SetTalking(false);
        }

        HasCompleted = true;
        ColorSortWalk.MovementLocked = false;
        SetPadVisible(false);

        if (phaseRound == null)
            phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();
        if (phaseRound != null)
            phaseRound.ArmTrainingAfterIntro();
        else if (station != null)
            station.SetScreenText("PRESS START");
    }

    IEnumerator RunCinematicDemo()
    {
        cutsceneRunning = true;
        ColorSortWalk.MovementLocked = true;
        SetTalkVisible(false);
        ClearDemoPlacedProps();
        demoFruitInBox = 0;
        demoVegInBox = 0;
        demoFocusInBox = 0;

        if (guidedCinemaOnly)
            KeepRiveraAtScenePose();

        yield return Fade(1f);
        if (station != null)
            station.SetScreenText("DEMO");

        if (guidedCinemaOnly)
            KeepRiveraAtScenePose();
        else
            PlaceRiveraAtPresenter();
        // Comfort: lock to Shot_Conveyor for the whole demo (no multi-angle cuts).
        SnapCinemaShot(ObjectPlacementIntroSceneSetup.ShotId.Conveyor, GetFrontConveyorFocus(), conveyorShot);
        BeginCinemaView();
        yield return null;

        yield return Fade(0f);
        yield return AnimateLetterbox(1f, 0.45f);

        if (rivera != null)
        {
            rivera.ReturnToIdle();
            rivera.SetTalking(true);
        }

        int phase = ObjectPlacementPhaseConfig.ActivePhase;
        if (phase >= 2)
            yield return RunPhaseNewBoxDemo(phase);
        else
            yield return RunPhase1Demo();

        if (rivera != null)
        {
            rivera.Agree();
            yield return new WaitForSeconds(0.8f);
            rivera.Clap();
        }

        yield return ShowGuide("Great. Now you try.", 1.6f);
        yield return AnimateLetterbox(0f, 0.4f);
        yield return Fade(1f);

        // Clear demo groceries only after the cutscene finishes (kept in boxes until now).
        ClearDemoPlacedProps();

        // Restore boxes while screen is black so training starts with crates at home.
        if (hasPendingBoxRestore)
        {
            RestoreBoxState(station != null ? station.yellowBox : null, pendingYellowRestore);
            RestoreBoxState(station != null ? station.redBox : null, pendingRedRestore);
            if (pendingFocusBox != null)
                RestoreBoxState(pendingFocusBox, pendingFocusRestore);
            hasPendingBoxRestore = false;
            pendingFocusBox = null;
        }

        RestoreIntroHiddenBoxes();
        if (conveyor != null)
            conveyor.ResetLeftBeltDirection();
        EndCinemaView();
        RestoreRivera();
        ClearGuide();
        RestoreHighlights();

        if (station != null)
            station.SetScreenText("PRESS START");

        yield return Fade(0f);
        cutsceneRunning = false;
    }

    IEnumerator RunGuidedCinemaRoutine()
    {
        yield return RunCinematicDemo();
        guidedCinemaFinished = true;
    }

    void SkipGuidedCinema()
    {
        if (!guidedCinemaOnly)
            return;

        StopAllCoroutines();
        cutsceneRunning = false;
        ClearDemoPlacedProps();
        if (hasPendingBoxRestore)
        {
            RestoreBoxState(station != null ? station.yellowBox : null, pendingYellowRestore);
            RestoreBoxState(station != null ? station.redBox : null, pendingRedRestore);
            if (pendingFocusBox != null)
                RestoreBoxState(pendingFocusBox, pendingFocusRestore);
            hasPendingBoxRestore = false;
            pendingFocusBox = null;
        }
        RestoreIntroHiddenBoxes();
        if (conveyor != null)
            conveyor.ResetLeftBeltDirection();
        EndCinemaView();
        if (riveraPoseSaved)
            RestoreRivera();
        ClearGuide();
        RestoreHighlights();
        SetLetterbox(0f);
        if (fadeImage != null)
        {
            Color fade = fadeImage.color;
            fade.a = 0f;
            fadeImage.color = fade;
        }
        ColorSortWalk.MovementLocked = false;
        guidedCinemaFinished = true;
    }

    IEnumerator RunPhase1Demo()
    {
        yield return ShowGuide("This is the sorting station.", beatPause);
        yield return ShowGuide("Yellow box = fruits. Red box = vegetables.", beatPause);
        yield return ShowGuide("Items arrive on the front conveyor belt.", 1.5f);

        DemoBeat[] beats =
        {
            new DemoBeat
            {
                id = "Fruit_banana",
                kind = ObjectPlacementGroceryKind.Fruit,
                guide = "YELLOW = FRUITS\nUse GRAB to pick up",
                tip = "Place fruits into the yellow box."
            },
            new DemoBeat
            {
                id = "Fruit_lemon",
                kind = ObjectPlacementGroceryKind.Fruit,
                guide = "Another fruit — same rule.\nGRAB → Yellow box",
                tip = "Watch it ride to the end first."
            },
            new DemoBeat
            {
                id = "Veg_tomato",
                kind = ObjectPlacementGroceryKind.Vegetable,
                guide = "RED = VEGETABLES\nUse GRAB to pick up",
                tip = "Place vegetables into the red box."
            },
            new DemoBeat
            {
                id = "Veg_carrot",
                kind = ObjectPlacementGroceryKind.Vegetable,
                guide = "Same for every red item.\nGRAB → Red box",
                tip = "Check the category before you place."
            },
        };

        for (int i = 0; i < beats.Length; i++)
            yield return PlayDemoBeat(beats[i]);

        if (conveyor != null)
            conveyor.StopConveyors();

        CacheIntroBoxes();
        yield return PlayBoxDeliveryDemo(introYellowBox, "Yellow", introRedBox, "Red");
    }

    IEnumerator RunPhaseNewBoxDemo(int phase)
    {
        phase = ProgressionConfig.ClampPhase(phase);
        CacheIntroBoxes();
        ShowPhaseBoxesVisible(phase);

        ObjectPlacementGroceryKind focusKind;
        string colorName;
        string categoryName;
        string inputLine;
        string priorLine;
        Transform focusBox;

        switch (phase)
        {
            case 3:
                focusKind = ObjectPlacementGroceryKind.Fragile;
                colorName = "Green";
                categoryName = "fragile items";
                inputLine = "NEW: GREEN = FRAGILE\nGrip from below / timed Grip.\nWatch the green box.";
                priorLine = "Yellow / Red / Blue boxes stay in play.\nThis demo only shows the new green box.";
                focusBox = introGreenBox;
                break;
            case 4:
                focusKind = ObjectPlacementGroceryKind.Gadget;
                colorName = "Brown";
                categoryName = "gadgets";
                inputLine = "NEW: BROWN = GADGETS\nTimed Trigger / Trigger.\nWatch the brown box.";
                priorLine = "Yellow / Red / Blue / Green stay in play.\nThis demo only shows the new brown box.";
                focusBox = introBrownBox;
                break;
            default:
                focusKind = ObjectPlacementGroceryKind.Beverage;
                colorName = "Blue";
                categoryName = "beverages";
                inputLine = "NEW: BLUE = BEVERAGES\nHold Grip AND Trigger together.\nWatch the blue box.";
                priorLine = "Yellow and Red boxes stay in play.\nThis demo only shows the new blue box.";
                focusBox = introBlueBox;
                break;
        }

        if (focusBox != null)
            focusBox.gameObject.SetActive(true);

        yield return ShowGuide(
            "Phase " + RomanPhase(phase) + " — new box color.\nHighlighting " + colorName + " for " + categoryName + ".",
            Mathf.Max(beatPause, 1.6f));
        yield return ShowGuide(priorLine, Mathf.Max(beatPause, 1.7f));
        PulseBox(focusBox, true);
        yield return ShowGuide(inputLine, Mathf.Max(beatPause, 1.85f));
        PulseBox(focusBox, false);

        yield return ShowGuide("Items arrive on the front conveyor belt.", 1.2f);

        DemoBeat[] beats = BuildFocusBeats(focusKind, colorName, categoryName, phase);
        for (int i = 0; i < beats.Length; i++)
            yield return PlayDemoBeat(beats[i]);

        if (conveyor != null)
            conveyor.StopConveyors();

        if (phase >= 4)
        {
            yield return ShowGuide(
                "Phase IV also swaps box places\nevery 5 items — stay alert.",
                1.6f);
        }

        yield return PlayBoxDeliveryDemo(focusBox, colorName, null, null);
    }

    static string RomanPhase(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2: return "II";
            case 3: return "III";
            case 4: return "IV";
            default: return "I";
        }
    }

    static DemoBeat[] BuildFocusBeats(
        ObjectPlacementGroceryKind kind,
        string colorName,
        string categoryName,
        int phase)
    {
        string upper = colorName.ToUpperInvariant();
        string inputHint;
        switch (kind)
        {
            case ObjectPlacementGroceryKind.Fragile:
                inputHint = "Grip from below / timed Grip";
                break;
            case ObjectPlacementGroceryKind.Gadget:
                inputHint = "Timed Trigger / Trigger";
                break;
            default:
                inputHint = "Grip AND Trigger";
                break;
        }

        string idA = FirstTemplateName(kind);
        string idB = SecondTemplateName(kind, idA);

        return new[]
        {
            new DemoBeat
            {
                id = idA,
                kind = kind,
                guide = upper + " = " + categoryName.ToUpperInvariant() + "\n" + inputHint,
                tip = "Place " + categoryName + " into the " + colorName.ToLowerInvariant() + " box."
            },
            new DemoBeat
            {
                id = idB,
                kind = kind,
                guide = "Another " + categoryName.TrimEnd('s') + " — same " + colorName + " box.\n" + inputHint,
                tip = phase >= 4
                    ? "Gadgets go in brown — watch for box swaps in play."
                    : "Check the new color before you place."
            },
        };
    }

    static string FirstTemplateName(ObjectPlacementGroceryKind kind)
    {
        ObjectPlacementItemLibrary.EnsureLoaded();
        GameObject[] pool = ObjectPlacementItemLibrary.ForKind(kind);
        if (pool != null && pool.Length > 0 && pool[0] != null)
            return pool[0].name;
        switch (kind)
        {
            case ObjectPlacementGroceryKind.Fragile: return "Fragile_glass";
            case ObjectPlacementGroceryKind.Gadget: return "Gadget_phone";
            default: return "Beverage_bottle";
        }
    }

    static string SecondTemplateName(ObjectPlacementGroceryKind kind, string first)
    {
        ObjectPlacementItemLibrary.EnsureLoaded();
        GameObject[] pool = ObjectPlacementItemLibrary.ForKind(kind);
        if (pool != null)
        {
            for (int i = 0; i < pool.Length; i++)
            {
                if (pool[i] != null && pool[i].name != first)
                    return pool[i].name;
            }
        }
        return first;
    }

    void CacheIntroBoxes()
    {
        if (station == null)
            return;

        introYellowBox = ResolveIntroBox(station.yellowBox, "Yellow Box");
        introRedBox = ResolveIntroBox(station.redBox, "Red Box");
        introBlueBox = ResolveIntroBox(station.blueBox, "Blue Box");
        introGreenBox = ResolveIntroBox(station.greenBox, "Green Box");
        introBrownBox = ResolveIntroBox(station.brownBox, "Brown Box");

        // Keep station refs filled when possible so other helpers stay consistent.
        if (station.yellowBox == null) station.yellowBox = introYellowBox;
        if (station.redBox == null) station.redBox = introRedBox;
        if (station.blueBox == null) station.blueBox = introBlueBox;
        if (station.greenBox == null) station.greenBox = introGreenBox;
        if (station.brownBox == null) station.brownBox = introBrownBox;

        if (station.boxesRoot != null)
            station.boxesRoot.gameObject.SetActive(true);
    }

    Transform ResolveIntroBox(Transform current, string objectName)
    {
        if (current != null)
            return current;
        if (station != null && station.boxesRoot != null)
        {
            Transform underRoot = station.boxesRoot.Find(objectName);
            if (underRoot != null)
                return underRoot;
        }

        GameObject go = GameObject.Find(objectName);
        return go != null ? go.transform : null;
    }

    /// <summary>
    /// Keep prior-phase boxes visible (Yellow/Red/…) so players know they still count;
    /// only the new color is demonstrated.
    /// </summary>
    void ShowPhaseBoxesVisible(int phase)
    {
        phase = ProgressionConfig.ClampPhase(phase);
        SetIntroBoxActive(introYellowBox, true);
        SetIntroBoxActive(introRedBox, true);
        SetIntroBoxActive(introBlueBox, phase >= 2);
        SetIntroBoxActive(introGreenBox, phase >= 3);
        SetIntroBoxActive(introBrownBox, phase >= 4);
    }

    static void SetIntroBoxActive(Transform box, bool active)
    {
        if (box != null)
            box.gameObject.SetActive(active);
    }

    void RestoreIntroHiddenBoxes()
    {
        // Legacy no-op list clear (we no longer hide prior boxes during Phase II–IV demos).
        introHiddenBoxes.Clear();
    }

    IEnumerator PlayBoxDeliveryDemo(Transform boxA, string labelA, Transform boxB, string labelB)
    {
        if (station == null)
            yield break;

        Transform boxBelt = station.beltSurfaceLeft != null ? station.beltSurfaceLeft : station.conveyorLeft;
        if (boxBelt == null)
            boxBelt = station.beltSurface != null ? station.beltSurface : station.conveyor;
        if (boxBelt == null || (boxA == null && boxB == null))
            yield break;

        if (rivera != null)
        {
            rivera.Point();
            yield return new WaitForSeconds(0.45f);
            rivera.SetTalking(true);
        }

        yield return ShowGuide("After sorting, place the box\non the left conveyor.", beatPause);

        float rideDir = GetBoxBeltRideDirection(boxBelt);
        Vector3 seat = GetFrontBeltSeat(boxBelt, -0.15f);

        if (boxA != null)
        {
            BoxAnimState stateA = CaptureBoxState(boxA);
            if (boxA == (station != null ? station.yellowBox : null))
                pendingYellowRestore = stateA;
            else if (boxA == (station != null ? station.redBox : null))
                pendingRedRestore = stateA;
            else
            {
                pendingFocusBox = boxA;
                pendingFocusRestore = stateA;
            }
            hasPendingBoxRestore = true;

            PrepareBoxForAnim(boxA);
            PulseBox(boxA, true);
            DetachBoxPreserveScale(boxA, stateA);
            yield return MoveTransformArc(boxA, seat, toBoxSeconds + 0.2f);
            SeatBoxOnBeltPreserveScale(boxA, boxBelt, seat, stateA);
            PulseBox(boxA, false);
            yield return ShowGuide((string.IsNullOrEmpty(labelA) ? "Box" : labelA) + " rides out…", 0.85f);
            yield return RideTransformOnBelt(boxA, boxBelt, rideDir, demoBoxRideDistance);
            if (boxA != null)
                boxA.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.35f);
        }

        if (boxB != null)
        {
            BoxAnimState stateB = CaptureBoxState(boxB);
            if (boxB == (station != null ? station.redBox : null))
                pendingRedRestore = stateB;
            else if (boxB == (station != null ? station.yellowBox : null))
                pendingYellowRestore = stateB;
            else
            {
                pendingFocusBox = boxB;
                pendingFocusRestore = stateB;
            }
            hasPendingBoxRestore = true;

            PrepareBoxForAnim(boxB);
            PulseBox(boxB, true);
            DetachBoxPreserveScale(boxB, stateB);
            yield return MoveTransformArc(boxB, seat, toBoxSeconds + 0.2f);
            SeatBoxOnBeltPreserveScale(boxB, boxBelt, seat, stateB);
            PulseBox(boxB, false);
            yield return ShowGuide((string.IsNullOrEmpty(labelB) ? "Box" : labelB) + " rides out…", 0.85f);
            yield return RideTransformOnBelt(boxB, boxBelt, rideDir, demoBoxRideDistance);
            if (boxB != null)
                boxB.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.35f);
        }

        if (conveyor != null)
            conveyor.StopConveyors();

        yield return ShowGuide("Demo complete.", 1.1f);
    }

    struct BoxAnimState
    {
        public bool valid;
        public Transform parent;
        public Vector3 localPos;
        public Quaternion localRot;
        public Vector3 localScale;
        public Vector3 worldPos;
        public Quaternion worldRot;
        public Vector3 lossyScale;
        public Rigidbody body;
        public bool wasKinematic;
        public bool usedGravity;
        public bool detectCollisions;
    }

    static BoxAnimState CaptureBoxState(Transform box)
    {
        BoxAnimState s = new BoxAnimState();
        if (box == null)
            return s;
        s.valid = true;
        s.parent = box.parent;
        s.localPos = box.localPosition;
        s.localRot = box.localRotation;
        s.localScale = box.localScale;
        s.worldPos = box.position;
        s.worldRot = box.rotation;
        s.lossyScale = box.lossyScale;
        s.body = box.GetComponent<Rigidbody>();
        if (s.body != null)
        {
            s.wasKinematic = s.body.isKinematic;
            s.usedGravity = s.body.useGravity;
            s.detectCollisions = s.body.detectCollisions;
        }
        return s;
    }

    static void PrepareBoxForAnim(Transform box)
    {
        if (box == null)
            return;
        Rigidbody body = box.GetComponent<Rigidbody>();
        if (body == null)
            return;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;
        body.useGravity = false;
        body.detectCollisions = false;
    }

    /// <summary>
    /// Unparent without inheriting belt non-uniform scale. Keep original world size.
    /// </summary>
    static void DetachBoxPreserveScale(Transform box, BoxAnimState s)
    {
        if (box == null || !s.valid)
            return;
        box.SetParent(null, true);
        // Parent is identity — localScale must equal original lossyScale.
        box.localScale = s.lossyScale;
    }

    static void RestoreBoxState(Transform box, BoxAnimState s)
    {
        if (box == null || !s.valid)
            return;
        box.gameObject.SetActive(true);
        box.SetParent(s.parent, false);
        box.localPosition = s.localPos;
        box.localRotation = s.localRot;
        box.localScale = s.localScale;
        if (s.body != null)
        {
            s.body.isKinematic = s.wasKinematic;
            s.body.useGravity = s.usedGravity;
            s.body.detectCollisions = s.detectCollisions;
            s.body.linearVelocity = Vector3.zero;
            s.body.angularVelocity = Vector3.zero;
        }
    }

    /// <summary>
    /// Seat point on the scene front BeltSurface using the same local.y as SortBox ride seating.
    /// </summary>
    static Vector3 GetFrontBeltSeat(Transform belt, float alongLocalX)
    {
        Vector3 local = new Vector3(alongLocalX, 0.12f, 0f);
        return belt.TransformPoint(local);
    }

    /// <summary>
    /// Place red beside yellow on the belt: same height, offset along belt.right by yellow footprint + gap.
    /// </summary>
    static Vector3 GetAdjacentBeltSeat(Transform belt, Transform yellowBox, Vector3 yellowWorldSeat)
    {
        float footprint = GetBoundsSizeAlong(yellowBox, belt.right);
        if (footprint < 0.15f)
            footprint = 0.45f;
        float gap = 0.08f;
        Vector3 along = belt.right;
        along.y = 0f;
        if (along.sqrMagnitude < 0.0001f)
            along = Vector3.right;
        along.Normalize();

        Vector3 seat = yellowWorldSeat + along * (footprint + gap);
        // Keep on belt top height (SortBox local.y = 0.12).
        Vector3 local = belt.InverseTransformPoint(seat);
        local.y = 0.12f;
        local.z = 0f;
        // Clamp along belt length so the crate stays on the surface.
        float halfLen = 0.95f;
        local.x = Mathf.Clamp(local.x, -halfLen, halfLen);
        return belt.TransformPoint(local);
    }

    static float GetBoundsSizeAlong(Transform target, Vector3 worldAxis)
    {
        if (target == null)
            return 0.45f;
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers == null || renderers.Length == 0)
            return 0.45f;

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);

        Vector3 axis = worldAxis.normalized;
        Vector3 ext = b.extents;
        // Project AABB extents onto axis (conservative footprint).
        float size = Mathf.Abs(axis.x) * ext.x * 2f
                   + Mathf.Abs(axis.y) * ext.y * 2f
                   + Mathf.Abs(axis.z) * ext.z * 2f;
        return Mathf.Max(0.2f, size);
    }

    /// <summary>
    /// Seat on belt in world space — do NOT parent under BeltSurface (non-uniform scale stretches crates).
    /// </summary>
    static void SeatBoxOnBeltPreserveScale(Transform box, Transform belt, Vector3 worldSeat, BoxAnimState s)
    {
        if (box == null || belt == null)
            return;
        if (box.parent != null)
            box.SetParent(null, true);
        box.position = worldSeat;
        box.rotation = Quaternion.Euler(0f, belt.eulerAngles.y, 0f);
        box.localScale = s.valid ? s.lossyScale : box.localScale;
    }

    IEnumerator PlayDemoBeat(DemoBeat beat)
    {
        Transform box = ResolveDemoBox(beat.kind);

        if (rivera != null)
        {
            rivera.Point();
            yield return new WaitForSeconds(0.55f);
            rivera.SetTalking(true);
        }

        PulseBox(box, true);
        yield return ShowGuide(beat.guide, beatPause);

        Transform itemBelt = GetItemBelt();
        float flowDir = GetItemBeltDirection(itemBelt);
        Vector3 spawn = ObjectPlacementStation.BeltSpawnPoint(itemBelt, flowDir);
        Vector3 stopper = ObjectPlacementStation.BeltStopPoint(itemBelt, flowDir, demoBeltStopPullback);
        int stackIndex = StackIndexForKind(beat.kind);
        Vector3 boxTarget = GetDemoBoxSeat(box, stopper, stackIndex);

        GameObject prop = SpawnDemoProp(beat.id, beat.kind, spawn);

        yield return ShowGuide("Riding the conveyor…", 0.85f);
        // Belt runs only while the item rides (same speed as gameplay FlowMarks).
        yield return RideDemoPropOnItemBelt(prop, spawn, stopper, flowDir);
        yield return ShowGuide("Stops at the end of the belt.", 1.2f);
        yield return ShowGuide(beat.tip, 1.25f);

        yield return MovePropArc(prop, boxTarget, toBoxSeconds);
        yield return new WaitForSeconds(0.45f);

        // Keep items inside the box until cutscene end.
        SettleDemoPropInBox(prop, box, boxTarget);
        IncrementStackForKind(beat.kind);

        PulseBox(box, false);
        yield return new WaitForSeconds(0.35f);
    }

    Transform ResolveDemoBox(ObjectPlacementGroceryKind kind)
    {
        CacheIntroBoxes();
        switch (ObjectPlacementPhaseConfig.BoxForKind(kind))
        {
            case ObjectPlacementSortBox.BoxId.Red: return introRedBox != null ? introRedBox : station?.redBox;
            case ObjectPlacementSortBox.BoxId.Blue: return introBlueBox != null ? introBlueBox : station?.blueBox;
            case ObjectPlacementSortBox.BoxId.Green: return introGreenBox != null ? introGreenBox : station?.greenBox;
            case ObjectPlacementSortBox.BoxId.Brown: return introBrownBox != null ? introBrownBox : station?.brownBox;
            default: return introYellowBox != null ? introYellowBox : station?.yellowBox;
        }
    }

    int StackIndexForKind(ObjectPlacementGroceryKind kind)
    {
        switch (kind)
        {
            case ObjectPlacementGroceryKind.Fruit: return demoFruitInBox;
            case ObjectPlacementGroceryKind.Vegetable: return demoVegInBox;
            default: return demoFocusInBox;
        }
    }

    void IncrementStackForKind(ObjectPlacementGroceryKind kind)
    {
        switch (kind)
        {
            case ObjectPlacementGroceryKind.Fruit:
                demoFruitInBox++;
                break;
            case ObjectPlacementGroceryKind.Vegetable:
                demoVegInBox++;
                break;
            default:
                demoFocusInBox++;
                break;
        }
    }

    /// <summary>
    /// Ride full BeltSurface length in local X from spawn end → stop end.
    /// </summary>
    IEnumerator RideDemoPropOnItemBelt(GameObject prop, Vector3 start, Vector3 end, float flowDir)
    {
        if (prop == null)
            yield break;

        Transform belt = GetItemBelt();
        float speed = conveyor != null ? Mathf.Max(0.10f, conveyor.BeltFlowSpeed) : 0.10f;

        if (conveyor != null)
            conveyor.StartConveyors();

        if (belt == null)
        {
            prop.transform.position = end;
            if (conveyor != null)
                conveyor.StopConveyors();
            yield break;
        }

        Vector3 localStart = belt.InverseTransformPoint(start);
        Vector3 localEnd = belt.InverseTransformPoint(end);
        localStart.y = ObjectPlacementStation.GetBeltTopLocalY(belt);
        localEnd.y = ObjectPlacementStation.GetBeltTopLocalY(belt);
        localStart.z = 0f;
        localEnd.z = 0f;

        // Guarantee travel toward flow direction across most of the belt.
        float minX, maxX;
        ObjectPlacementStation.GetBeltLocalXRange(belt, out minX, out maxX);
        float inset = Mathf.Max(0.05f, demoBeltStopPullback);
        if (flowDir < 0f)
        {
            localStart.x = maxX - inset;
            localEnd.x = minX + inset;
        }
        else
        {
            localStart.x = minX + inset;
            localEnd.x = maxX - inset;
        }

        prop.transform.position = belt.TransformPoint(localStart);

        float dist = Mathf.Abs(localEnd.x - localStart.x);
        float traveled = 0f;
        float sign = localEnd.x >= localStart.x ? 1f : -1f;

        while (prop != null && traveled < dist - 0.001f)
        {
            float step = speed * Time.deltaTime;
            float remain = dist - traveled;
            if (step > remain)
                step = remain;
            traveled += step;
            Vector3 local = localStart;
            local.x = localStart.x + sign * traveled;
            prop.transform.position = belt.TransformPoint(local);
            yield return null;
        }

        if (prop != null)
            prop.transform.position = belt.TransformPoint(localEnd);

        if (conveyor != null)
            conveyor.StopConveyors();
    }

    Transform GetItemBelt()
    {
        return station != null ? station.ItemBelt : null;
    }

    float GetItemBeltDirection(Transform belt)
    {
        // Front item belt scrolls toward the left (gameplay / cutscene same).
        return -1f;
    }

    float GetBoxBeltRideDirection(Transform belt)
    {
        if (station == null || belt == null)
            return 1f;

        Transform tunnel = station.supplyBoxLeft;
        if (tunnel == null && station.conveyorLeft != null)
            tunnel = station.conveyorLeft.Find("ExitTunnel");
        if (tunnel == null)
            return 1f;

        Vector3 toTunnel = tunnel.position - belt.position;
        // Match gameplay: boxes ride into the ExitTunnel / supply.
        return Vector3.Dot(toTunnel, belt.right) >= 0f ? 1f : -1f;
    }

    IEnumerator RideTransformOnBelt(Transform target, Transform belt, float direction, float distance)
    {
        if (target == null || belt == null)
            yield break;

        float speed = conveyor != null ? Mathf.Max(0.10f, conveyor.BeltFlowSpeed * 1.5f) : 0.15f;
        if (conveyor != null)
        {
            // Cutscene-only: reverse left BeltSurface + FlowMarks vs gameplay default (-1).
            conveyor.SetLeftBeltDirection(1f);
            conveyor.StartConveyors();
            conveyor.SetLeftBeltActive(true);
        }

        Vector3 axis = belt.right * (Mathf.Sign(direction) == 0f ? 1f : Mathf.Sign(direction));
        float moved = 0f;
        while (target != null && target.gameObject.activeInHierarchy && moved < distance)
        {
            float step = speed * Time.deltaTime;
            target.position += axis * step;
            moved += step;
            yield return null;
        }

        if (conveyor != null)
        {
            conveyor.StopConveyors();
            conveyor.ResetLeftBeltDirection();
        }
    }

    /// <summary>Outgoing end of front BeltSurface (small inset only).</summary>
    Vector3 GetDemoBeltStop(Vector3 spawn)
    {
        Transform belt = GetItemBelt();
        return ObjectPlacementStation.BeltStopPoint(belt, GetItemBeltDirection(belt), demoBeltStopPullback);
    }

    static Vector3 GetDemoBoxSeat(Transform box, Vector3 fallback, int stackIndex)
    {
        if (box == null)
            return fallback + Vector3.up * 0.2f;

        float y = 0.12f + stackIndex * 0.08f;
        float x = (stackIndex % 2 == 0) ? -0.06f : 0.06f;
        float z = (stackIndex < 2) ? 0.04f : -0.04f;
        return box.TransformPoint(new Vector3(x, y, z));
    }

    void SettleDemoPropInBox(GameObject prop, Transform box, Vector3 worldSeat)
    {
        if (prop == null)
            return;

        if (box != null)
            prop.transform.SetParent(box, true);
        prop.transform.position = worldSeat;

        // Disable colliders so the grocery flap can close after the item leaves the mouth.
        Collider[] cols = prop.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
            cols[i].enabled = false;

        if (!demoPlacedProps.Contains(prop))
            demoPlacedProps.Add(prop);
    }

    void ClearDemoPlacedProps()
    {
        for (int i = 0; i < demoPlacedProps.Count; i++)
        {
            if (demoPlacedProps[i] != null)
                Destroy(demoPlacedProps[i]);
        }
        demoPlacedProps.Clear();
        demoFruitInBox = 0;
        demoVegInBox = 0;
        demoFocusInBox = 0;
    }

    Vector3 GetBeltSpawn()
    {
        Transform belt = GetItemBelt();
        if (belt != null)
            return ObjectPlacementStation.BeltSpawnPoint(belt, GetItemBeltDirection(belt));
        if (station != null && station.grocerySpawnPoint != null)
            return station.grocerySpawnPoint.position;
        return station != null ? station.transform.position + Vector3.up * 0.9f : Vector3.zero;
    }

    Vector3 GetBeltStopper()
    {
        Transform belt = GetItemBelt();
        if (belt != null)
            return ObjectPlacementStation.BeltStopPoint(belt, GetItemBeltDirection(belt), demoBeltStopPullback);
        return GetBeltSpawn() + Vector3.left * 0.8f;
    }

    void KeepRiveraAtScenePose()
    {
        if (riveraRoot == null)
            return;

        riveraSavedPos = riveraRoot.position;
        riveraSavedRot = riveraRoot.rotation;
        riveraPoseSaved = true;
        HoldRiveraAtScenePose();
    }

    void HoldRiveraAtScenePose()
    {
        if (riveraRoot == null)
            return;

        Vector3 pos;
        Quaternion rot;
        if (!ModuleHallwaySpawnFix.TryGetAuthoredRiveraPose(out pos, out rot))
            return;

        riveraRoot.SetPositionAndRotation(pos, rot);
        DrRiveraMotion motion = riveraRoot.GetComponent<DrRiveraMotion>();
        if (motion != null)
            motion.TurnTo(rot);
    }

    void PlaceRiveraAtPresenter()
    {
        if (riveraRoot == null || station == null)
            return;

        riveraSavedPos = riveraRoot.position;
        riveraSavedRot = riveraRoot.rotation;
        riveraPoseSaved = true;

        Vector3 focus = GetWideFocus();
        Vector3 camPos;
        Quaternion camRot;
        ComputeCinemaPose(focus, wideShot, out camPos, out camRot);
        Vector3 side = Vector3.Cross(Vector3.up, (focus - camPos).normalized);
        if (side.sqrMagnitude < 0.01f)
            side = station.transform.right;
        side.Normalize();

        Vector3 stand = focus - (focus - camPos).normalized * 0.15f + side * 0.95f;
        stand.y = station.transform.position.y;
        Vector3 look = focus - stand;
        look.y = 0f;
        if (look.sqrMagnitude < 0.01f)
            look = -side;
        DrRiveraMotion.Place(riveraRoot, stand, Quaternion.LookRotation(look.normalized, Vector3.up));
    }

    void RestoreRivera()
    {
        if (riveraRoot == null || !riveraPoseSaved)
            return;
        DrRiveraMotion.Place(riveraRoot, riveraSavedPos, riveraSavedRot);
        riveraPoseSaved = false;
    }

    Vector3 GetDemoFocus() => GetBoxesFocus();

    Vector3 GetWideFocus()
    {
        Vector3 boxes = GetBoxesFocus();
        Vector3 belt = GetFrontConveyorFocus();
        Vector3 riveraPos = riveraRoot != null ? riveraRoot.position + Vector3.up * 1.2f : boxes;
        return (boxes + belt + riveraPos) / 3f;
    }

    Vector3 GetBoxesFocus()
    {
        if (station == null)
            return Vector3.zero;
        Transform y = station.yellowBox;
        Transform r = station.redBox;
        if (y != null && r != null)
            return (y.position + r.position) * 0.5f + Vector3.up * 0.2f;
        if (y != null)
            return y.position + Vector3.up * 0.2f;
        if (r != null)
            return r.position + Vector3.up * 0.2f;
        if (station.boxesRoot != null)
            return station.boxesRoot.position + Vector3.up * 0.25f;
        return station.transform.position + Vector3.up * 1f;
    }

    Vector3 GetFrontConveyorFocus()
    {
        if (station == null)
            return GetBoxesFocus();
        Transform belt = station.beltSurface != null ? station.beltSurface : station.conveyor;
        if (belt != null)
            return belt.position + Vector3.up * 0.15f;
        return GetBoxesFocus();
    }

    /// <summary>
    /// Preferred view direction: from player/XR origin toward the station (flat).
    /// Keeps shots on the same side of the room so blends stay comfortable.
    /// </summary>
    Vector3 GetPreferredViewDir(Vector3 focus)
    {
        Vector3 toPlayer = Vector3.back;
        if (xrOrigin != null)
        {
            Transform origin = xrOrigin.Origin != null ? xrOrigin.Origin.transform : xrOrigin.transform;
            toPlayer = origin.position - focus;
            toPlayer.y = 0f;
        }
        if (toPlayer.sqrMagnitude < 0.01f && station != null)
        {
            toPlayer = -station.transform.forward;
            toPlayer.y = 0f;
        }
        if (toPlayer.sqrMagnitude < 0.01f)
            toPlayer = Vector3.back;
        return toPlayer.normalized;
    }

    void ComputeCinemaPose(Vector3 focus, CinemaShotTuning tuning, out Vector3 pos, out Quaternion rot)
    {
        Vector3 viewDir = GetPreferredViewDir(focus);
        Vector3 right = Vector3.Cross(Vector3.up, viewDir);
        if (right.sqrMagnitude < 0.0001f)
            right = Vector3.right;
        right.Normalize();

        float dist = Mathf.Max(0.6f, tuning.distance);
        float height = tuning.height;
        float lateral = tuning.lateral;
        pos = focus - viewDir * dist + right * lateral + Vector3.up * height;

        // Soft floor clamp — avoid clipping through the ground plane.
        float minY = station != null ? station.transform.position.y + 0.55f : 0.55f;
        if (pos.y < minY)
            pos.y = minY;

        Vector3 lookAt = focus + Vector3.up * tuning.lookHeight;
        Vector3 look = lookAt - pos;
        if (look.sqrMagnitude < 0.0001f)
            look = -viewDir;
        rot = Quaternion.LookRotation(look.normalized, Vector3.up);
    }

    void ApplyCinemaPose(Vector3 pos, Quaternion rot)
    {
        EnsureCinemaCamera();
        if (cinemaCam == null)
            return;
        cinemaCam.transform.SetPositionAndRotation(pos, rot);
        if (cinemaFov > 10f)
            cinemaCam.fieldOfView = cinemaFov;
        if (hmdCamera != null && cinemaActive)
            hmdCamera.fieldOfView = cinemaFov;
    }

    void ResolveShotPose(
        ObjectPlacementIntroSceneSetup.ShotId shotId,
        Vector3 fallbackFocus,
        CinemaShotTuning fallbackTuning,
        out Vector3 pos,
        out Quaternion rot)
    {
        if (sceneSetup == null)
            sceneSetup = Object.FindAnyObjectByType<ObjectPlacementIntroSceneSetup>();

        if (useOnlyConveyorShot)
        {
            shotId = ObjectPlacementIntroSceneSetup.ShotId.Conveyor;
            fallbackFocus = GetFrontConveyorFocus();
            fallbackTuning = conveyorShot;
        }

        if (sceneSetup != null && sceneSetup.TryGetShotPose(shotId, out pos, out rot))
            return;

        ComputeCinemaPose(fallbackFocus, fallbackTuning, out pos, out rot);
    }

    void SnapCinemaShot(
        ObjectPlacementIntroSceneSetup.ShotId shotId,
        Vector3 fallbackFocus,
        CinemaShotTuning fallbackTuning)
    {
        Vector3 pos;
        Quaternion rot;
        ResolveShotPose(shotId, fallbackFocus, fallbackTuning, out pos, out rot);
        ApplyCinemaPose(pos, rot);
    }

    IEnumerator BlendCinemaShot(
        ObjectPlacementIntroSceneSetup.ShotId shotId,
        Vector3 fallbackFocus,
        CinemaShotTuning fallbackTuning,
        float duration)
    {
        // Single locked shot — no blends (avoids VR nausea).
        if (useOnlyConveyorShot)
            yield break;

        EnsureCinemaCamera();
        if (cinemaCam == null)
            yield break;

        Vector3 startPos = cinemaCam.transform.position;
        Quaternion startRot = cinemaCam.transform.rotation;
        Vector3 endPos;
        Quaternion endRot;
        ResolveShotPose(shotId, fallbackFocus, fallbackTuning, out endPos, out endRot);

        float d = Mathf.Max(0.05f, duration);
        float t = 0f;
        while (t < d)
        {
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, t / d);
            ApplyCinemaPose(Vector3.Lerp(startPos, endPos, u), Quaternion.Slerp(startRot, endRot, u));
            yield return null;
        }
        ApplyCinemaPose(endPos, endRot);
    }

    void FrameCinemaCamera(float push)
    {
        SnapCinemaShot(ObjectPlacementIntroSceneSetup.ShotId.Conveyor, GetFrontConveyorFocus(), conveyorShot);
    }

    IEnumerator PushInCamera(float pushAmount, float duration)
    {
        if (useOnlyConveyorShot)
            yield break;
        yield return BlendCinemaShot(
            ObjectPlacementIntroSceneSetup.ShotId.Conveyor,
            GetFrontConveyorFocus(),
            conveyorShot,
            duration > 0f ? duration : camBlendSeconds);
    }

    void BeginCinemaView()
    {
        if (hmdCamera == null || cinemaCam == null)
            return;

        camSavedWorldPos = hmdCamera.transform.position;
        camSavedWorldRot = hmdCamera.transform.rotation;
        camSavedFov = hmdCamera.fieldOfView;
        camPoseSaved = true;
        DisablePoseDrivers();
        cinemaActive = true;
        cinemaCam.enabled = false; // drive HMD cam from cinema pose (no separate VR camera conflict)
        if (cinemaFov > 10f)
        {
            cinemaCam.fieldOfView = cinemaFov;
            hmdCamera.fieldOfView = cinemaFov;
        }
        // Snap HMD cam to current cinema framing (tracking disabled for comfort-controlled shots).
        hmdCamera.transform.SetPositionAndRotation(cinemaCam.transform.position, cinemaCam.transform.rotation);

        // Subtitles bind to the active HMD/camera used by Screen Space - Camera.
        EnsureEffectsUi();
        if (effectsCanvas != null)
            effectsCanvas.worldCamera = hmdCamera;
    }

    void EndCinemaView()
    {
        cinemaActive = false;
        if (hmdCamera != null && camPoseSaved)
        {
            hmdCamera.transform.SetPositionAndRotation(camSavedWorldPos, camSavedWorldRot);
            hmdCamera.fieldOfView = camSavedFov;
        }
        RestorePoseDrivers();
        camPoseSaved = false;
        if (cinemaCam != null)
            cinemaCam.enabled = false;
    }

    void LateUpdate()
    {
        if (guidedCinemaOnly && cutsceneRunning && riveraPoseSaved)
            HoldRiveraAtScenePose();

        if (!cinemaActive || hmdCamera == null || cinemaCam == null)
            return;
        // Keep HMD camera locked to cinematic pose while tracking is disabled.
        hmdCamera.transform.SetPositionAndRotation(cinemaCam.transform.position, cinemaCam.transform.rotation);
    }

    void DisablePoseDrivers()
    {
        disabledPoseDrivers.Clear();
        if (hmdCamera == null)
            return;

#if ENABLE_INPUT_SYSTEM
        TrackedPoseDriver[] drivers = hmdCamera.GetComponentsInParent<TrackedPoseDriver>(true);
        for (int i = 0; i < drivers.Length; i++)
        {
            if (drivers[i] != null && drivers[i].enabled)
            {
                drivers[i].enabled = false;
                disabledPoseDrivers.Add(drivers[i]);
            }
        }
#endif
        // Also disable any XR pose drivers on camera offset.
        MonoBehaviour[] behaviours = hmdCamera.GetComponentsInParent<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour b = behaviours[i];
            if (b == null || !b.enabled)
                continue;
            string n = b.GetType().Name;
            if (n.IndexOf("TrackedPose", System.StringComparison.OrdinalIgnoreCase) >= 0
                || n.IndexOf("TrackedPoseDriver", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (!disabledPoseDrivers.Contains(b))
                {
                    b.enabled = false;
                    disabledPoseDrivers.Add(b);
                }
            }
        }
    }

    void RestorePoseDrivers()
    {
        for (int i = 0; i < disabledPoseDrivers.Count; i++)
        {
            if (disabledPoseDrivers[i] != null)
                disabledPoseDrivers[i].enabled = true;
        }
        disabledPoseDrivers.Clear();
    }

    void PulseBox(Transform box, bool on)
    {
        if (!on)
        {
            RestoreHighlights();
            return;
        }
        RestoreHighlights();
        if (box == null)
            return;
        Renderer[] renderers = box.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer r = renderers[i];
            if (r == null || r.material == null)
                continue;
            highlightRenderers.Add(r);
            Color baseCol = r.material.HasProperty("_BaseColor")
                ? r.material.GetColor("_BaseColor")
                : (r.material.HasProperty("_Color") ? r.material.GetColor("_Color") : Color.white);
            highlightRestore.Add(baseCol);

            bool hadEmission = false;
            Color emission = Color.black;
            if (r.material.HasProperty("_EmissionColor"))
            {
                emission = r.material.GetColor("_EmissionColor");
                hadEmission = emission.maxColorComponent > 0.01f;
            }
            highlightRestoreEmission.Add(emission);
            highlightHadEmission.Add(hadEmission);

            Color glow = Color.Lerp(baseCol, Color.white, 0.45f);
            glow *= 1.35f;
            if (r.material.HasProperty("_BaseColor"))
                r.material.SetColor("_BaseColor", glow);
            if (r.material.HasProperty("_Color"))
                r.material.SetColor("_Color", glow);
            if (r.material.HasProperty("_EmissionColor"))
            {
                r.material.EnableKeyword("_EMISSION");
                r.material.SetColor("_EmissionColor", glow * 0.35f);
            }
        }
    }

    void RestoreHighlights()
    {
        for (int i = 0; i < highlightRenderers.Count; i++)
        {
            Renderer r = highlightRenderers[i];
            if (r == null || r.material == null)
                continue;
            Color c = highlightRestore[i];
            if (r.material.HasProperty("_BaseColor"))
                r.material.SetColor("_BaseColor", c);
            if (r.material.HasProperty("_Color"))
                r.material.SetColor("_Color", c);

            if (r.material.HasProperty("_EmissionColor"))
            {
                Color emission = i < highlightRestoreEmission.Count
                    ? highlightRestoreEmission[i]
                    : Color.black;
                bool had = i < highlightHadEmission.Count && highlightHadEmission[i];
                r.material.SetColor("_EmissionColor", emission);
                if (!had)
                    r.material.DisableKeyword("_EMISSION");
            }
        }
        highlightRenderers.Clear();
        highlightRestore.Clear();
        highlightRestoreEmission.Clear();
        highlightHadEmission.Clear();
    }

    GameObject SpawnDemoProp(string id, ObjectPlacementGroceryKind kind, Vector3 worldPos)
    {
        ObjectPlacementItemLibrary.EnsureLoaded();
        GameObject template = FindItemTemplate(id, kind);
        GameObject go;
        if (template != null)
            go = ObjectPlacementItemLibrary.Spawn(template, kind, null);
        else
            go = null;

        if (go == null)
        {
            string fallback = id.Replace("Fruit_", string.Empty).Replace("Veg_", string.Empty);
            go = ObjectPlacementGroceryFactory.Create(fallback, kind);
        }

        go.name = "IntroDemo_" + id;
        go.transform.SetParent(null, true);
        go.transform.position = worldPos;
        go.transform.rotation = Quaternion.identity;

        // Keep ObjectPlacementGroceryItem so RubberFlap Grocery opens like gameplay.
        // Disable grab / self-belt Update by not binding host and clearing grab.
        var grab = go.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grab != null)
        {
            grab.enabled = false;
            Destroy(grab);
        }

        Collider[] cols = go.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i].enabled = true;
            cols[i].isTrigger = true;
        }

        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb == null)
            rb = go.GetComponentInChildren<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.detectCollisions = true;
        }
        return go;
    }

    static GameObject FindItemTemplate(string id, ObjectPlacementGroceryKind kind)
    {
        ObjectPlacementItemLibrary.EnsureLoaded();
        GameObject[] pool = ObjectPlacementItemLibrary.ForKind(kind);
        if (pool == null || pool.Length == 0)
            return null;

        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null && pool[i].name == id)
                return pool[i];
        }

        // Partial match (e.g. "banana" inside "Fruit_banana").
        string key = id
            .Replace("Fruit_", string.Empty)
            .Replace("Veg_", string.Empty)
            .Replace("Beverage_", string.Empty)
            .Replace("Fragile_", string.Empty)
            .Replace("Gadget_", string.Empty);
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null &&
                pool[i].name.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return pool[i];
        }

        return pool[0];
    }

    IEnumerator MovePropLinear(GameObject prop, Vector3 end, float duration)
    {
        if (prop == null)
            yield break;
        Vector3 start = prop.transform.position;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, duration));
            prop.transform.position = Vector3.Lerp(start, end, u);
            prop.transform.Rotate(0f, 40f * Time.deltaTime, 0f, Space.World);
            yield return null;
        }
        prop.transform.position = end;
    }

    IEnumerator MovePropArc(GameObject prop, Vector3 end, float duration)
    {
        if (prop == null)
            yield break;
        yield return MoveTransformArc(prop.transform, end, duration, spin: true);
    }

    IEnumerator MoveTransformArc(Transform target, Vector3 end, float duration, bool spin = false)
    {
        if (target == null)
            yield break;
        Vector3 start = target.position;
        Vector3 mid = Vector3.Lerp(start, end, 0.5f) + Vector3.up * 0.45f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            float e = u * u * (3f - 2f * u);
            Vector3 a = Vector3.Lerp(start, mid, e);
            Vector3 b = Vector3.Lerp(mid, end, e);
            target.position = Vector3.Lerp(a, b, e);
            if (spin)
                target.Rotate(0f, 110f * Time.deltaTime, 0f, Space.World);
            yield return null;
        }
        target.position = end;
    }

    IEnumerator TypeLine(string line)
    {
        RiveraDialoguePager.BeginLine(talkText);
        yield return RiveraDialoguePager.TypePaged(
            talkText,
            line,
            talkFontSize,
            typeCharsPerSecond,
            pageHoldSeconds);
    }

    IEnumerator ShowGuide(string text, float hold)
    {
        EnsureEffectsUi();
        if (effectsCanvas != null && hmdCamera != null)
            effectsCanvas.worldCamera = hmdCamera;
        SetGuide(text);
        yield return new WaitForSeconds(hold);
    }

    void SetGuide(string text)
    {
        bool has = !string.IsNullOrEmpty(text);
        if (effectsCanvas != null)
        {
            effectsCanvas.enabled = true;
            if (hmdCamera != null)
                effectsCanvas.worldCamera = hmdCamera;
            effectsCanvas.gameObject.SetActive(true);
        }
        if (guidePlate != null)
        {
            guidePlate.enabled = true;
            guidePlate.gameObject.SetActive(has);
            Color c = guidePlate.color;
            c.a = has ? 0.78f : 0f;
            guidePlate.color = c;
        }
        if (guideText != null)
        {
            guideText.gameObject.SetActive(has);
            guideText.enableAutoSizing = false;
            guideText.fontSize = guideFontSize;
            guideText.color = Color.white;
            guideText.alpha = 1f;
            guideText.text = text ?? string.Empty;
        }
    }

    void ClearGuide() => SetGuide(string.Empty);

    IEnumerator Fade(float targetAlpha)
    {
        if (fadeImage == null)
            EnsureEffectsUi();
        if (fadeImage == null)
            yield break;

        Color c = fadeImage.color;
        float start = c.a;
        float t = 0f;
        while (t < fadeSeconds)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / Mathf.Max(0.01f, fadeSeconds));
            c.a = Mathf.Lerp(start, targetAlpha, u);
            fadeImage.color = c;
            yield return null;
        }
        c.a = targetAlpha;
        fadeImage.color = c;
    }

    IEnumerator AnimateLetterbox(float target, float duration)
    {
        float start = letterboxTop != null ? letterboxTop.color.a : 0f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.SmoothStep(0f, 1f, t / Mathf.Max(0.01f, duration));
            SetLetterbox(Mathf.Lerp(start, target, u));
            yield return null;
        }
        SetLetterbox(target);
    }

    void SetLetterbox(float alpha)
    {
        Color c = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha));
        if (letterboxTop != null)
            letterboxTop.color = c;
        if (letterboxBottom != null)
            letterboxBottom.color = c;
        if (vignetteImage != null)
            vignetteImage.color = new Color(0f, 0f, 0f, Mathf.Clamp01(alpha) * 0.25f);
    }

    void SetTalkVisible(bool on)
    {
        if (talkCanvas != null)
            talkCanvas.SetActive(on);
    }

    void SetPadVisible(bool on)
    {
        if (dialogueStarted || HasCompleted)
        {
            // Once stepped on / completed, never show again this session.
            ConsumeDialoguePad();
            return;
        }

        if (dialogueZone == null)
            return;

        dialogueZone.SetActive(on);
        if (dialoguePadCollider != null)
            dialoguePadCollider.enabled = on;
    }
}

/// <summary>Emission pulse on Dialogue circle — does not scale (keeps trigger world size stable).</summary>
public class ObjectPlacementDialoguePadPulse : MonoBehaviour
{
    Material mat;
    Color baseColor;
    bool ready;

    void Awake()
    {
        MeshRenderer mr = GetComponent<MeshRenderer>();
        if (mr == null)
            return;
        mat = mr.material;
        if (mat.HasProperty("_EmissionColor"))
            baseColor = mat.GetColor("_EmissionColor");
        else if (mat.HasProperty("_BaseColor"))
            baseColor = mat.GetColor("_BaseColor");
        else
            return;
        ready = true;
    }

    void Update()
    {
        if (!ready || mat == null)
            return;
        float e = 1.35f + Mathf.Sin(Time.time * 2.6f) * 0.4f;
        if (mat.HasProperty("_EmissionColor"))
            mat.SetColor("_EmissionColor", baseColor * e);
    }
}

/// <summary>Trigger on the scene Dialogue circle CapsuleCollider.</summary>
public class ObjectPlacementDialogueTrigger : MonoBehaviour
{
    ObjectPlacementIntroDirector director;
    bool fired;

    public void Bind(ObjectPlacementIntroDirector host)
    {
        director = host;
        fired = false;
    }

    void OnTriggerEnter(Collider other)
    {
        if (fired || director == null || other == null || !IsPlayer(other))
            return;
        fired = true;
        director.OnPlayerEnteredDialogue();
    }

    static bool IsPlayer(Collider other)
    {
        // Primary: CharacterController used by ColorSortWalk on XR Origin.
        if (other.GetComponent<CharacterController>() != null)
            return true;
        if (other.GetComponentInParent<CharacterController>() != null)
            return true;
        if (other.CompareTag("Player"))
            return true;
        return false;
    }
}
