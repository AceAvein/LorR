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
/// Batch I: Simulation opening only.
/// After THAT Simulation module loads, play the narrative story cinema, then objective + Start.
/// Guided opening is left unchanged.
/// Captions are storyboard layout cues only — no invented Dr. Alex lines.
/// </summary>
[DefaultExecutionOrder(-400)]
[DisallowMultipleComponent]
public class StoryCutsceneDirector : MonoBehaviour
{
    const float ShotHoldSeconds = 2.35f;
    const float FadeSeconds = 0.45f;
    const float CinemaFov = 55f;

    static StoryCutsceneDirector instance;
    static bool finishedThisScene;

    Camera hmdCamera;
    Camera cinemaCam;
    Transform cinemaRig;
    Canvas overlayCanvas;
    Image fadeImage;
    Image letterboxTop;
    Image letterboxBottom;
    TMP_Text captionText;
    TMP_Text skipHintText;
    bool cinemaActive;
    bool skipRequested;
    bool playing;
    Vector3 camSavedWorldPos;
    Quaternion camSavedWorldRot;
    float camSavedFov;
    bool camPoseSaved;
    readonly List<Behaviour> disabledPoseDrivers = new List<Behaviour>();
    Coroutine playRoutine;

    struct StoryShot
    {
        public Transform marker;
        public string caption;
        public bool lookAtRivera;
    }

    public static bool HasFinished
    {
        get
        {
            if (!ModuleScenes.IsPlayModule(SceneManager.GetActiveScene().name))
                return true;
            return finishedThisScene;
        }
    }

    public static bool IsPlaying()
    {
        return instance != null && instance.playing && !finishedThisScene;
    }

    public static bool IsBlockingObjective()
    {
        return IsPlaying();
    }

    public static bool CanPressStart()
    {
        return HasFinished;
    }

    public static IEnumerator WaitUntilFinished()
    {
        yield return null;
        float waited = 0f;
        while (!HasFinished)
        {
            waited += Time.unscaledDeltaTime;
            if (instance == null && waited > 0.35f)
                yield break;
            yield return null;
        }
    }

    public static void ShowObjectiveNow()
    {
        GameObject screen = FindObjectiveScreen();
        if (screen == null)
            return;
        ObjectiveScreenFit.Apply();
        screen.SetActive(true);
    }

    public static bool TrySkip()
    {
        if (!IsPlaying())
            return false;

        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
            TrySkipGuidedOpeningCinema();

        instance.skipRequested = true;
        return true;
    }

    static void TrySkipGuidedOpeningCinema()
    {
        ObjectPlacementIntroDirector.TrySkipGuidedCinema();
        PenTraceIntroDirector.TrySkipGuidedCinema();
        BallDropIntroDirector.TrySkipGuidedCinema();
        ReactionLightIntroDirector.TrySkipGuidedCinema();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreate(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        instance = null;
        finishedThisScene = false;
        TryCreate(scene);
    }

    static void TryCreate(Scene scene)
    {
        if (!scene.IsValid() || !ModuleScenes.IsPlayModule(scene.name))
        {
            finishedThisScene = true;
            return;
        }

        HideObjectiveScreen();

        if (LorRDevSettings.SkipCutscenesAndDialogue)
        {
            finishedThisScene = true;
            PreparePenTraceStoryProps();
            ShowObjectiveNow();
            if (ModuleScenes.IsColorSort(scene.name) && ModuleScenes.IsGuided(scene.name))
                ModuleHallwaySpawnFix.PlaceNpcNearUserNow();
            return;
        }

        if (Object.FindAnyObjectByType<StoryCutsceneDirector>() != null)
            return;

        finishedThisScene = false;
        GameObject host = new GameObject("StoryCutsceneDirector");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<StoryCutsceneDirector>();
    }

    void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        finishedThisScene = false;
        playing = true;
        HideObjectiveScreen();
        LockWalk(true);
        if (ModuleScenes.IsColorSort(SceneManager.GetActiveScene().name)
            && ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
            ModuleHallwaySpawnFix.RestoreAuthoredRiveraPose();
        if (!ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
        {
            PreparePenTraceStoryProps();
            PrepareReactionLightStoryBoard();
        }
        ResolveCamera();
        EnsureOverlay();
        EnsureCinemaCamera();
        playRoutine = StartCoroutine(PlayStory());
    }

    void Start()
    {
        if (playing)
        {
            HideObjectiveScreen();
            if (ModuleScenes.IsColorSort(SceneManager.GetActiveScene().name)
                && ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
                ModuleHallwaySpawnFix.RestoreAuthoredRiveraPose();
            if (!ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
            {
                PreparePenTraceStoryProps();
                PrepareReactionLightStoryBoard();
            }
        }
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
        HideReactionLightStoryBoard();
        RestoreCinema();
    }

    void LateUpdate()
    {
        if (playing)
        {
            HideObjectiveScreen();
            if (ModuleScenes.IsColorSort(SceneManager.GetActiveScene().name)
                && ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
                ModuleHallwaySpawnFix.RestoreAuthoredRiveraPose();
            if (!ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
            {
                PreparePenTraceStoryProps();
                PrepareReactionLightStoryBoard();
            }
        }

        if (!cinemaActive || hmdCamera == null || cinemaCam == null)
            return;

        HideObjectiveScreen();
        hmdCamera.transform.SetPositionAndRotation(cinemaCam.transform.position, cinemaCam.transform.rotation);
    }

    IEnumerator PlayStory()
    {
        playing = true;
        skipRequested = false;
        HideObjectiveScreen();
        LockWalk(true);
        if (!ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
        {
            PreparePenTraceStoryProps();
            PrepareReactionLightStoryBoard();
        }

        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
        {
            HideOverlay();
            yield return null;
            if (!skipRequested)
                yield return PlayGuidedOpeningCinema();
            FinishStory();
            yield break;
        }

        Debug.Log("[StoryCutscene] Simulation narrative cinema for " + SceneManager.GetActiveScene().name);
        List<StoryShot> shots = BuildShots();
        EnsureOverlay();
        SetCaption(string.Empty);
        SetSkipHint(true);
        SetLetterbox(true);

        yield return FadeTo(1f);
        if (skipRequested)
        {
            FinishStory();
            yield break;
        }

        BeginCinema();
        if (shots.Count > 0)
            SnapToShot(shots[0]);

        yield return FadeTo(0f);

        for (int i = 0; i < shots.Count; i++)
        {
            if (skipRequested)
                break;

            if (i > 0)
            {
                yield return FadeTo(1f);
                if (skipRequested)
                    break;
                SnapToShot(shots[i]);
                yield return FadeTo(0f);
            }

            SetCaption(shots[i].caption);
            float held = 0f;
            while (held < ShotHoldSeconds && !skipRequested)
            {
                held += Time.deltaTime;
                yield return null;
            }
        }

        // Storyboard Ball Drop beat: fade back to 1st person.
        yield return FadeTo(1f);
        SetCaption(string.Empty);
        RestoreCinema();
        yield return FadeTo(0f);
        SetLetterbox(false);
        SetSkipHint(false);
        FinishStory();
    }

    IEnumerator PlayGuidedOpeningCinema()
    {
        string scene = SceneManager.GetActiveScene().name;
        if (ModuleScenes.IsColorSort(scene))
            yield return ObjectPlacementIntroDirector.PlayGuidedCinematicDemo(this);
        else if (ModuleScenes.IsPenTrace(scene))
            yield return PenTraceIntroDirector.PlayGuidedCinematicDemo(this);
        else if (ModuleScenes.IsBallDrop(scene))
            yield return BallDropIntroDirector.PlayGuidedCinematicDemo(this);
        else if (ModuleScenes.IsReactionLight(scene))
            yield return ReactionLightIntroDirector.PlayGuidedCinematicDemo(this);
    }

    void FinishStory()
    {
        if (finishedThisScene)
            return;

        if (playRoutine != null)
        {
            StopCoroutine(playRoutine);
            playRoutine = null;
        }

        skipRequested = false;
        playing = false;
        SetCaption(string.Empty);
        SetSkipHint(false);
        SetLetterbox(false);
        SetFadeAlpha(0f);
        RestoreCinema();
        HideOverlay();
        finishedThisScene = true;
        ShowObjectiveNow();
        PreparePenTraceStoryProps();
        HideReactionLightStoryBoard();
        UnlockWalkAfterStory();
        if (ModuleScenes.IsColorSort(SceneManager.GetActiveScene().name)
            && ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
            ModuleHallwaySpawnFix.PlaceNpcNearUserNow();
    }

    static void PreparePenTraceStoryProps()
    {
        if (!ModuleScenes.IsPenTrace(SceneManager.GetActiveScene().name))
            return;

        PatternManager.HideTable1SetCompletePrompt();
        PatternManager patterns = Object.FindFirstObjectByType<PatternManager>(FindObjectsInactive.Include);
        if (patterns != null)
            patterns.HideAllSetCompletePrompts();

        PenSelect penSelect = Object.FindFirstObjectByType<PenSelect>(FindObjectsInactive.Include);
        if (penSelect != null)
            penSelect.ShowStationPensLockedForDemo();
    }

    static void PrepareReactionLightStoryBoard()
    {
        if (!ModuleScenes.IsReactionLight(SceneManager.GetActiveScene().name))
            return;

        ReactionLightRound round = ReactionLightRound.Instance;
        if (round == null)
            round = Object.FindFirstObjectByType<ReactionLightRound>(FindObjectsInactive.Include);
        if (round != null)
            round.ShowStoryCutsceneBoard();
    }

    static void HideReactionLightStoryBoard()
    {
        if (!ModuleScenes.IsReactionLight(SceneManager.GetActiveScene().name))
            return;

        ReactionLightRound round = ReactionLightRound.Instance;
        if (round == null)
            round = Object.FindFirstObjectByType<ReactionLightRound>(FindObjectsInactive.Include);
        if (round != null)
            round.HideStoryCutsceneBoard();
    }

    List<StoryShot> BuildShots()
    {
        List<StoryShot> shots = new List<StoryShot>();
        string scene = SceneManager.GetActiveScene().name;

        if (ModuleScenes.IsColorSort(scene))
        {
            ObjectPlacementIntroSceneSetup setup = Object.FindAnyObjectByType<ObjectPlacementIntroSceneSetup>(FindObjectsInactive.Include);
            AddShot(shots, setup != null ? setup.GetShot(ObjectPlacementIntroSceneSetup.ShotId.Wide) : null,
                "Items need to be sorted for donation.");
            AddShot(shots, setup != null ? setup.GetShot(ObjectPlacementIntroSceneSetup.ShotId.Conveyor) : null,
                "Items arrive to be sorted.");
            Transform finalWide = setup != null ? setup.GetShot(ObjectPlacementIntroSceneSetup.ShotId.FinalWide) : null;
            if (finalWide == null && setup != null)
                finalWide = setup.GetShot(ObjectPlacementIntroSceneSetup.ShotId.Wide);
            AddShot(shots, finalWide, "Sorting stations wait in the training room.");
        }
        else if (ModuleScenes.IsPenTrace(scene))
        {
            PenTraceIntroSceneSetup setup = Object.FindAnyObjectByType<PenTraceIntroSceneSetup>(FindObjectsInactive.Include);
            AddShot(shots, setup != null ? setup.shotPenSelect : null,
                "Pens are laid out on the workstation.");
            AddShot(shots, setup != null ? setup.shotTableOverview : null,
                "Trace the path on the paper at each desk.");
        }
        else if (ModuleScenes.IsBallDrop(scene))
        {
            BallDropIntroSceneSetup setup = Object.FindAnyObjectByType<BallDropIntroSceneSetup>(FindObjectsInactive.Include);
            AddShot(shots, setup != null ? setup.shotPoleOverview : null,
                "The training court is ready.");
            shots.Add(new StoryShot { lookAtRivera = true, caption = string.Empty });
            AddShot(shots, ResolveBallDropEnterCourtShot(setup),
                "Enter the half court.");
        }
        else if (ModuleScenes.IsReactionLight(scene))
        {
            ReactionLightIntroSceneSetup setup = Object.FindAnyObjectByType<ReactionLightIntroSceneSetup>(FindObjectsInactive.Include);
            shots.Add(new StoryShot { caption = "The training lobby leads to the generator rooms." });
            AddShot(shots, setup != null ? setup.shotBoardOverview : null,
                "Correct lights unlock the next room.");
        }

        if (shots.Count == 0)
            shots.Add(new StoryShot { caption = string.Empty });

        return shots;
    }

    static void AddShot(List<StoryShot> shots, Transform marker, string caption)
    {
        shots.Add(new StoryShot { marker = marker, caption = caption ?? string.Empty });
    }

    static Transform ResolveBallDropEnterCourtShot(BallDropIntroSceneSetup setup)
    {
        if (setup != null && setup.shotLeftCatch != null)
            return setup.shotLeftCatch;

        Transform named = FindNamed("Shot_LeftCatch");
        if (named != null)
            return named;

        Transform existing = FindNamed("StoryShot_BallDropEnterCourt");
        if (existing != null)
            return existing;

        Transform stance = FindNamed("TrainingStanceMarker");
        Transform arc = FindNamed("BallDropOverheadArc");
        Vector3 look = arc != null ? arc.position + Vector3.up * 0.85f
            : (stance != null ? stance.position + Vector3.forward * 1.4f + Vector3.up * 0.9f : Vector3.up);
        Vector3 from = stance != null ? stance.position : look + Vector3.back * 1.8f;
        Vector3 away = from - look;
        away.y = 0f;
        if (away.sqrMagnitude < 0.01f)
            away = Vector3.back;
        away.Normalize();

        GameObject shot = new GameObject("StoryShot_BallDropEnterCourt");
        shot.transform.position = from + away * 1.55f + Vector3.up * 1.48f;
        shot.transform.rotation = Quaternion.LookRotation((look - shot.transform.position).normalized, Vector3.up);
        return shot.transform;
    }

    static Transform FindNamed(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.transform : null;
    }

    void SnapToShot(StoryShot shot)
    {
        EnsureCinemaCamera();
        if (cinemaCam == null)
            return;

        if (shot.lookAtRivera)
        {
            Transform rivera = FindRivera();
            if (rivera != null)
            {
                Vector3 look = rivera.position + Vector3.up * 1.45f;
                Vector3 pos = look + rivera.forward * 2.2f + Vector3.up * 0.15f;
                if (hmdCamera != null)
                    pos = look + (hmdCamera.transform.position - look).normalized * 2.2f + Vector3.up * 0.1f;
                cinemaCam.transform.position = pos;
                cinemaCam.transform.rotation = Quaternion.LookRotation((look - pos).normalized, Vector3.up);
                cinemaActive = true;
                return;
            }
        }

        if (shot.marker != null)
        {
            cinemaCam.transform.SetPositionAndRotation(shot.marker.position, shot.marker.rotation);
            cinemaActive = true;
            return;
        }

        // No marker: stay in the current first-person spawn view.
        if (hmdCamera != null)
        {
            cinemaCam.transform.SetPositionAndRotation(hmdCamera.transform.position, hmdCamera.transform.rotation);
            cinemaActive = false;
            RestorePoseDrivers();
            if (camPoseSaved && hmdCamera != null)
            {
                hmdCamera.transform.SetPositionAndRotation(camSavedWorldPos, camSavedWorldRot);
                hmdCamera.fieldOfView = camSavedFov;
            }
        }
    }

    void BeginCinema()
    {
        ResolveCamera();
        EnsureCinemaCamera();
        if (hmdCamera == null || cinemaCam == null)
            return;

        if (!camPoseSaved)
        {
            camSavedWorldPos = hmdCamera.transform.position;
            camSavedWorldRot = hmdCamera.transform.rotation;
            camSavedFov = hmdCamera.fieldOfView;
            camPoseSaved = true;
        }

        DisablePoseDrivers();
        cinemaActive = true;
        cinemaCam.enabled = false;
        hmdCamera.fieldOfView = CinemaFov;
        hmdCamera.transform.SetPositionAndRotation(cinemaCam.transform.position, cinemaCam.transform.rotation);
        if (overlayCanvas != null)
            overlayCanvas.worldCamera = hmdCamera;
    }

    void RestoreCinema()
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

    void ResolveCamera()
    {
        XROrigin origin = Object.FindFirstObjectByType<XROrigin>();
        hmdCamera = origin != null && origin.Camera != null ? origin.Camera : Camera.main;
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
        cinemaCam.fieldOfView = CinemaFov;
        if (hmdCamera != null)
        {
            cinemaCam.clearFlags = hmdCamera.clearFlags;
            cinemaCam.backgroundColor = hmdCamera.backgroundColor;
            cinemaCam.cullingMask = hmdCamera.cullingMask;
        }

        AudioListener listener = camGo.GetComponent<AudioListener>();
        if (listener != null)
            Destroy(listener);
    }

    void EnsureOverlay()
    {
        ResolveCamera();
        if (hmdCamera == null)
            return;

        Transform existing = hmdCamera.transform.Find("StoryCutsceneCanvas");
        GameObject canvasGo = existing != null ? existing.gameObject : new GameObject("StoryCutsceneCanvas");
        canvasGo.transform.SetParent(hmdCamera.transform, false);

        overlayCanvas = canvasGo.GetComponent<Canvas>();
        if (overlayCanvas == null)
            overlayCanvas = canvasGo.AddComponent<Canvas>();
        overlayCanvas.renderMode = RenderMode.ScreenSpaceCamera;
        overlayCanvas.worldCamera = hmdCamera;
        overlayCanvas.planeDistance = 0.42f;
        overlayCanvas.overrideSorting = true;
        overlayCanvas.sortingOrder = 5100;

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        if (scaler == null)
            scaler = canvasGo.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(2048f, 1536f);
        scaler.matchWidthOrHeight = 0.5f;

        if (canvasGo.GetComponent<CanvasGroup>() == null)
        {
            CanvasGroup group = canvasGo.AddComponent<CanvasGroup>();
            group.alpha = 1f;
            group.interactable = false;
            group.blocksRaycasts = false;
        }

        fadeImage = EnsureFullImage(canvasGo.transform, "StoryFade", new Color(0f, 0f, 0f, 0f));
        letterboxTop = EnsureBar(canvasGo.transform, "StoryLetterboxTop", true);
        letterboxBottom = EnsureBar(canvasGo.transform, "StoryLetterboxBottom", false);
        captionText = EnsureCaption(canvasGo.transform, "StoryCaption", 42f, new Vector2(0.08f, 0.14f), new Vector2(0.92f, 0.28f));
        skipHintText = EnsureCaption(canvasGo.transform, "StorySkipHint", 28f, new Vector2(0.08f, 0.04f), new Vector2(0.92f, 0.12f));
        skipHintText.text = "Press X to skip";
        canvasGo.SetActive(true);
    }

    Image EnsureFullImage(Transform parent, string name, Color color)
    {
        Transform t = parent.Find(name);
        GameObject go = t != null ? t.gameObject : new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt == null)
            rt = go.AddComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image image = go.GetComponent<Image>();
        if (image == null)
            image = go.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return image;
    }

    Image EnsureBar(Transform parent, string name, bool top)
    {
        Image image = EnsureFullImage(parent, name, new Color(0f, 0f, 0f, 0f));
        RectTransform rt = image.rectTransform;
        if (top)
        {
            rt.anchorMin = new Vector2(0f, 0.88f);
            rt.anchorMax = Vector2.one;
        }
        else
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = new Vector2(1f, 0.12f);
        }
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return image;
    }

    TMP_Text EnsureCaption(Transform parent, string name, float size, Vector2 min, Vector2 max)
    {
        Transform t = parent.Find(name);
        GameObject go = t != null ? t.gameObject : new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        if (rt == null)
            rt = go.AddComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        TextMeshProUGUI text = go.GetComponent<TextMeshProUGUI>();
        if (text == null)
            text = go.AddComponent<TextMeshProUGUI>();
        if (TMP_Settings.defaultFontAsset != null)
            text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = size;
        text.alignment = TextAlignmentOptions.Center;
        text.color = Color.white;
        text.raycastTarget = false;
        text.text = string.Empty;
        return text;
    }

    IEnumerator FadeTo(float target)
    {
        if (fadeImage == null)
            yield break;

        float start = fadeImage.color.a;
        float t = 0f;
        while (t < FadeSeconds && !skipRequested)
        {
            t += Time.deltaTime;
            SetFadeAlpha(Mathf.Lerp(start, target, Mathf.Clamp01(t / FadeSeconds)));
            yield return null;
        }

        SetFadeAlpha(skipRequested ? 0f : target);
    }

    void SetFadeAlpha(float alpha)
    {
        if (fadeImage == null)
            return;
        Color c = fadeImage.color;
        c.a = alpha;
        fadeImage.color = c;
    }

    void SetLetterbox(bool on)
    {
        float a = on ? 0.92f : 0f;
        if (letterboxTop != null)
        {
            Color c = letterboxTop.color;
            c.a = a;
            letterboxTop.color = c;
        }
        if (letterboxBottom != null)
        {
            Color c = letterboxBottom.color;
            c.a = a;
            letterboxBottom.color = c;
        }
    }

    void SetCaption(string text)
    {
        if (captionText != null)
            captionText.text = text ?? string.Empty;
    }

    void SetSkipHint(bool on)
    {
        if (skipHintText != null)
            skipHintText.gameObject.SetActive(on);
    }

    void HideOverlay()
    {
        if (overlayCanvas != null)
            overlayCanvas.gameObject.SetActive(false);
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
        MonoBehaviour[] behaviours = hmdCamera.GetComponentsInParent<MonoBehaviour>(true);
        for (int i = 0; i < behaviours.Length; i++)
        {
            MonoBehaviour b = behaviours[i];
            if (b == null || !b.enabled)
                continue;
            string n = b.GetType().Name;
            if (n.IndexOf("TrackedPose", System.StringComparison.OrdinalIgnoreCase) < 0)
                continue;
            if (!disabledPoseDrivers.Contains(b))
            {
                b.enabled = false;
                disabledPoseDrivers.Add(b);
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

    static void HideObjectiveScreen()
    {
        GameObject screen = FindObjectiveScreen();
        if (screen != null)
            screen.SetActive(false);
    }

    static GameObject FindObjectiveScreen()
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && transforms[i].name == "ObjectiveScreen")
                return transforms[i].gameObject;
        }
        return null;
    }

    static Transform FindRivera()
    {
        GameObject rivera = GameObject.Find("Dr. Rivera");
        return rivera != null ? rivera.transform : null;
    }

    static bool IsGuidedScene()
    {
        string scene = SceneManager.GetActiveScene().name;
        return ModuleScenes.IsGuided(scene)
            || ObjectPlacementGuidedMode.IsActive
            || PenTraceGuidedMode.IsActive
            || BallDropGuidedMode.IsActive
            || ReactionLightGuidedMode.IsActive;
    }

    static void LockWalk(bool locked)
    {
        ColorSortWalk.MovementLocked = locked;
        PenTraceWalk.MovementLocked = locked;
        BallDropWalk.MovementLocked = locked;
        ReactionLightWalk.MovementLocked = locked;
        if (ModuleScenes.IsBallDrop(SceneManager.GetActiveScene().name))
        {
            BallDropWalk walk = BallDropWalk.FindActive();
            if (walk != null)
                walk.SetWalkLocked(locked);
        }
    }

    static void UnlockWalkAfterStory()
    {
        // Unguided intro still owns walk until Objective Start.
        if (!IsGuidedScene())
            return;
        LockWalk(false);
    }
}
