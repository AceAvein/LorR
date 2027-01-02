using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PatternManager : MonoBehaviour
{
    public GameObject[] patterns;
    public PathManager pathManager;
    public bool generateRandomPatterns;

    struct Recipe
    {
        public int kind;
        public int count;
        public float amp;
        public float span;
        public int passes;
        public int stars;
    }

    class GuideStar
    {
        public GameObject root;
        public MeshRenderer fill;
        public bool collected;
        public Vector3 worldPoint;
    }

    const float StarReach = 0.045f;
    const int StarPool = 3;
    const float LetterStroke = 6.3f / 59f;
    // TracingBoard is local-rotated -90° X; lift is applied by SnapPointsToPaperSurface.
    const float GuideSurfaceLift = 0f;
    const float PaperSurfaceLift = 0.01f;
    const float GuideLineWidthEasy = PenTracePhaseConfig.WidthPhaseI;
    const float GuideLineWidthModerate = PenTracePhaseConfig.WidthPhaseII;
    const float GuideLineWidthHard = PenTracePhaseConfig.WidthPhaseIII;
    static readonly Color GuideLineColor = new Color(0.2f, 0.85f, 0.35f, 1f);

    int activePhase = 1;
    int currentPattern;

    public int ActivePhase => activePhase;
    LineRenderer generatedPath;
    TextMeshPro startLabel;
    TextMeshPro endLabel;
    TextMeshPro setPromptLabel;
    const string SetCompletePromptName = PenTraceSetCompletePrompt.ObjectName;
    readonly List<Vector3> generatedPoints = new List<Vector3>();
    readonly List<Vector3> worldPoints = new List<Vector3>();
    readonly List<Recipe> deck = new List<Recipe>();
    int easyCount;
    int moderateCount;
    int hardCount;
    readonly List<GuideStar> stars = new List<GuideStar>();
    readonly List<float> starDistances = new List<float>();
    int nextRecipe = -1;
    bool guidedLessonShell;
    float guidedStartedAt;
    static Mesh starMesh;
    static Material starMaterial;

    public bool GuidedLessonShellActive => guidedLessonShell;

    void Start()
    {
        // Legacy Guided-only scene (pre same-scene migration).
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !PenTraceGuidedMode.IsActive)
            return;

        // Same-scene Guided: lesson owns first paths.
        if (PenTraceGuidedMode.IsActive)
        {
            for (int i = 0; i < patterns.Length; i++)
            {
                if (patterns[i] != null)
                    patterns[i].SetActive(false);
            }
            HideAllSetCompletePrompts();
            return;
        }

        // Intro cutscene owns the first board reveal — defer live path until unlock.
        if (PenTraceIntroDirector.InstancePending())
        {
            for (int i = 0; i < patterns.Length; i++)
            {
                if (patterns[i] != null)
                    patterns[i].SetActive(false);
            }
            HideAllSetCompletePrompts();
            return;
        }

        HideAllSetCompletePrompts();

        if (generateRandomPatterns)
            ShowGenerated(true);
        else
            ShowPattern(currentPattern);
    }

    /// <summary>
    /// Called after intro unlock so Set1 gets a real playable GeneratedGuide.
    /// </summary>
    public void BeginTrainingPaths()
    {
        // Guided never starts the Simulation deck / Easy announce.
        if (PenTraceGuidedMode.IsActive || guidedLessonShell)
            return;
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name))
            return;

        HideAllSetCompletePrompts();

        if (generateRandomPatterns)
            ShowGenerated(true);
        else
            ShowPattern(0);
    }

    public void BeginGuidedLessonShell()
    {
        guidedLessonShell = true;
        guidedStartedAt = Time.time;
        for (int i = 0; i < patterns.Length; i++)
        {
            if (patterns[i] != null)
                patterns[i].SetActive(false);
        }

        HideGuidedPath();
        if (pathManager != null)
            pathManager.ClearRound();

        GameObject results = FindNamedResultsScreen();
        if (results != null)
            results.SetActive(false);
    }

    /// <summary>
    /// Show a gated tutorial path on Desk 1 for Guided lesson.
    /// </summary>
    public void ShowTutorialRecipe(PenTraceRecipe src, float guideWidth)
    {
        for (int i = 0; i < patterns.Length; i++)
        {
            if (patterns[i] != null)
                patterns[i].SetActive(false);
        }

        EnsureGeneratedGuide();
        // Force CurrentSetIndex = 0 (TracingBoard_Set1).
        nextRecipe = 1;

        Recipe recipe = ToRecipe(src);
        FillRecipe(recipe);
        generatedPath.transform.localPosition = new Vector3(0f, GuideSurfaceLift, 0f);
        StyleGeneratedGuide(guideWidth);

        PlaceIntroTracingAreaOnSet1();
        FitPointsToActivePaper();
        SnapPointsToPaperSurface();

        generatedPath.gameObject.SetActive(true);
        generatedPath.positionCount = generatedPoints.Count;
        generatedPath.SetPositions(generatedPoints.ToArray());

        PlaceLabel(startLabel, 0);
        PlaceLabel(endLabel, generatedPoints.Count - 1);
        if (startLabel != null)
            startLabel.gameObject.SetActive(true);
        if (endLabel != null)
            endLabel.gameObject.SetActive(true);
        PlaceStars(recipe.stars, true);

        if (pathManager != null)
        {
            pathManager.guideWorldWidth = guideWidth;
            pathManager.tracePath = generatedPath;
            pathManager.traceEnd = endLabel != null ? endLabel.transform : null;
            pathManager.ResetPattern();
        }
    }

    /// <summary>Guided tutorial finished — Results + Proceed Simulation. No timed practice.</summary>
    public void EndGuidedLessonShowResults()
    {
        guidedLessonShell = false;
        HideGuidedPath();

        GameObject screen = FindNamedResultsScreen();
        if (screen == null)
            return;

        Transform t = screen.transform;
        while (t != null)
        {
            if (!t.gameObject.activeSelf)
                t.gameObject.SetActive(true);
            t = t.parent;
        }

        screen.SetActive(true);
        ResultsScreen results = screen.GetComponent<ResultsScreen>();
        if (results == null)
            results = screen.AddComponent<ResultsScreen>();

        if (pathManager != null)
            pathManager.CommitCurrentPattern();

        float timeUsed = guidedStartedAt > 0f ? Time.time - guidedStartedAt : 0f;
        RoundReport report = new RoundReport();
        if (pathManager != null)
            report = pathManager.BuildReport(timeUsed, 0f, true);
        results.Show(report);
    }

    /// <summary>Obsolete path — Guided must not start Simulation play.</summary>
    public void EndGuidedLessonAndStartPractice()
    {
        EndGuidedLessonShowResults();
    }

    static GameObject FindNamedResultsScreen()
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && transforms[i].name == "ResultsScreen")
                return transforms[i].gameObject;
        }

        return null;
    }

    /// <summary>
    /// Build a Phase I Easy path on TracingBoard_Set1 for the intro demo.
    /// Does not wire PathManager scoring or tier announcements.
    /// </summary>
    public bool TryPrepareIntroDemoPath(int variant, List<Vector3> worldOut)
    {
        return TryPrepareIntroDemoPath(IntroRecipe(variant), GuideLineWidthEasy, worldOut);
    }

    /// <summary>
    /// Build an intro demo path from a phase recipe + guide width (Phase II–IV cutscene samples).
    /// </summary>
    public bool TryPrepareIntroDemoPath(PenTraceRecipe src, float guideWidth, List<Vector3> worldOut)
    {
        return TryPrepareIntroDemoPath(ToRecipe(src), guideWidth, worldOut);
    }

    bool TryPrepareIntroDemoPath(Recipe recipe, float guideWidth, List<Vector3> worldOut)
    {
        if (worldOut == null)
            return false;
        worldOut.Clear();

        if (patterns == null || patterns.Length == 0)
            return false;

        for (int i = 0; i < patterns.Length; i++)
        {
            if (patterns[i] != null)
                patterns[i].SetActive(false);
        }

        EnsureGeneratedGuide();
        // Force CurrentSetIndex = 0 (TracingBoard_Set1 / TraceDesk Easy).
        nextRecipe = 1;

        FillRecipe(recipe);
        generatedPath.transform.localPosition = new Vector3(0f, GuideSurfaceLift, 0f);
        StyleGeneratedGuide(Mathf.Max(0.005f, guideWidth));

        PlaceIntroTracingAreaOnSet1();
        FitPointsToActivePaper();
        SnapPointsToPaperSurface();

        generatedPath.gameObject.SetActive(true);
        generatedPath.positionCount = generatedPoints.Count;
        generatedPath.SetPositions(generatedPoints.ToArray());

        PlaceLabel(startLabel, 0);
        PlaceLabel(endLabel, generatedPoints.Count - 1);
        if (startLabel != null)
            startLabel.gameObject.SetActive(true);
        if (endLabel != null)
            endLabel.gameObject.SetActive(true);
        PlaceStars(0);

        BuildWorldPath();
        worldOut.AddRange(worldPoints);
        return worldOut.Count >= 2;
    }

    public void HideIntroDemoPath()
    {
        if (generatedPath != null)
        {
            generatedPath.gameObject.SetActive(false);
            PlaceStars(0);
        }
        if (startLabel != null)
            startLabel.gameObject.SetActive(false);
        if (endLabel != null)
            endLabel.gameObject.SetActive(false);

        Countdown countdown = FindFirstObjectByType<Countdown>(FindObjectsInactive.Include);
        TracingTimer timer = FindFirstObjectByType<TracingTimer>(FindObjectsInactive.Include);
        if (countdown != null && countdown.tracingArea != null
            && (timer == null || !timer.IsRunning))
            countdown.tracingArea.SetActive(false);
    }

    void PlaceIntroTracingAreaOnSet1()
    {
        Countdown countdown = FindFirstObjectByType<Countdown>(FindObjectsInactive.Include);
        if (countdown == null)
            return;

        countdown.PlaceTracingArea();
        if (countdown.tracingArea != null)
            countdown.tracingArea.SetActive(true);
    }

    static Recipe IntroRecipe(int variant)
    {
        switch (Mathf.Abs(variant) % 3)
        {
            case 1:
                // Zigzag — used for wrong-path drift demo (2nd beat).
                return new Recipe { kind = 1, count = 2, amp = 0.09f, span = 0.22f, passes = 1, stars = 0 };
            case 2:
                // Smooth hills for 3rd path — steps (kind 3) looked cut/sunken in cinema.
                return new Recipe { kind = 4, count = 2, amp = 0.08f, span = 0.22f, passes = 1, stars = 0 };
            default:
                return new Recipe { kind = 0, count = 2, amp = 0.09f, span = 0.22f, passes = 1, stars = 0 };
        }
    }

    public void ShowGuidedPath()
    {
        for (int i = 0; i < patterns.Length; i++)
            patterns[i].SetActive(false);

        EnsureGeneratedGuide();
        Recipe recipe = new Recipe
        {
            kind = 0,
            count = 1,
            amp = 0.1f,
            span = 0.55f,
            passes = 1,
            stars = 3
        };
        FillRecipe(recipe);

        generatedPath.gameObject.SetActive(true);
        generatedPath.positionCount = generatedPoints.Count;
        generatedPath.SetPositions(generatedPoints.ToArray());

        PlaceLabel(startLabel, 0);
        PlaceLabel(endLabel, generatedPoints.Count - 1);
        if (startLabel != null)
            startLabel.gameObject.SetActive(true);
        if (endLabel != null)
            endLabel.gameObject.SetActive(true);
        PlaceStars(3, true);

        pathManager.guideWorldWidth = GuideLineWidthEasy;
        pathManager.tracePath = generatedPath;
        pathManager.traceEnd = endLabel.transform;
        pathManager.ResetPattern();
    }

    public void HideGuidedPath()
    {
        if (generatedPath != null)
            generatedPath.gameObject.SetActive(false);
        if (startLabel != null)
            startLabel.gameObject.SetActive(false);
        if (endLabel != null)
            endLabel.gameObject.SetActive(false);
        if (generatedPath != null)
            PlaceStars(0);
    }

    public void ShowPattern(int index)
    {
        for (int i = 0; i < patterns.Length; i++)
            patterns[i].SetActive(i == index);

        currentPattern = index;

        Transform pattern = patterns[index].transform;
        LineRenderer newTracePath = pattern.Find("TracePath").GetComponent<LineRenderer>();
        Transform newTraceEnd = pattern.Find("TraceEnd");

        pathManager.tracePath = newTracePath;
        pathManager.traceEnd = newTraceEnd;
        pathManager.ResetPattern();
        RefreshTracingHud();
        AnnounceTier(TierOf(index));
    }

    /// <summary>
    /// True after finishing Desk 1 or Desk 2 (3 patterns each) with more patterns left.
    /// Same 3×3 desk flow for every phase.
    /// </summary>
    public bool NeedsNextTablePrompt()
    {
        if (guidedLessonShell || !generateRandomPatterns)
            return false;
        if (deck.Count <= 0 || nextRecipe <= 0 || nextRecipe >= deck.Count)
            return false;
        return nextRecipe % PenTraceBoards.PatternsPerSet == 0;
    }

    public bool DeckFinished()
    {
        return generateRandomPatterns && deck.Count > 0 && nextRecipe >= deck.Count;
    }

    public string NextTablePromptMessage()
    {
        return "Set Complete — Move to next table";
    }

    /// <summary>
    /// After 3 patterns (all phases): clear pattern + pen ink from paper, then show
    /// scene-authored SetCompletePrompt without changing its Hierarchy orientation.
    /// </summary>
    public IEnumerator ShowNextTablePrompt(float holdSeconds)
    {
        // Remove guide / pen writing / labels first so the prompt does not overlap.
        HideTrainingPatternForSetPrompt();

        HideAllSetCompletePrompts();
        // Table 1 paper stays blank. Next-table text is only for later desks.
        if (CurrentSetIndex <= 0)
        {
            yield return new WaitForSeconds(Mathf.Max(0.5f, holdSeconds));
            yield break;
        }

        GameObject prompt = FindSetCompletePrompt(CurrentSetIndex);
        if (prompt != null)
        {
            PenTraceSetCompletePrompt marker = prompt.GetComponent<PenTraceSetCompletePrompt>();
            if (marker == null)
                marker = prompt.AddComponent<PenTraceSetCompletePrompt>();
            marker.PrepareForShow();
            prompt.SetActive(true);
            setPromptLabel = prompt.GetComponent<TextMeshPro>();
        }
        else
            Debug.LogWarning("PatternManager: missing SetCompletePrompt under TracingBoard_Set" + (CurrentSetIndex + 1));

        yield return new WaitForSeconds(Mathf.Max(0.5f, holdSeconds));

        if (prompt != null)
            prompt.SetActive(false);
        setPromptLabel = null;
    }

    public void HideTrainingPatternForSetPrompt()
    {
        HideGuidedPath();

        if (pathManager != null)
        {
            pathManager.ClearInkOnly();
            pathManager.tracePath = null;
            pathManager.traceEnd = null;
        }

        if (PenTrail.Active != null)
            PenTrail.Active.ClearInk();

        for (int i = 0; i < patterns.Length; i++)
        {
            if (patterns[i] != null)
                patterns[i].SetActive(false);
        }
    }

    public void HideAllSetCompletePrompts()
    {
        for (int i = 0; i < PenTraceBoards.SetCount; i++)
        {
            GameObject prompt = FindSetCompletePrompt(i);
            if (prompt != null)
                prompt.SetActive(false);
        }
    }

    public static void HideTable1SetCompletePrompt()
    {
        Transform paper = PenTraceBoards.FindSet(0);
        if (paper == null)
            return;

        Transform child = paper.Find(PenTraceSetCompletePrompt.AnchorName + "/" + PenTraceSetCompletePrompt.ObjectName);
        if (child == null)
            child = paper.Find(PenTraceSetCompletePrompt.ObjectName);
        if (child != null)
            child.gameObject.SetActive(false);
    }

    static GameObject FindSetCompletePrompt(int setIndex)
    {
        Transform paper = PenTraceBoards.FindSet(setIndex);
        if (paper == null)
            return null;

        Transform child = paper.Find(PenTraceSetCompletePrompt.AnchorName + "/" + SetCompletePromptName);
        if (child == null)
            child = paper.Find(SetCompletePromptName);
        return child != null ? child.gameObject : null;
    }

    public void NextPattern()
    {
        if (guidedLessonShell)
            return;
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !PenTraceGuidedMode.IsActive)
            return;

        if (generateRandomPatterns)
        {
            if (deck.Count > 0 && nextRecipe >= deck.Count)
            {
                HideTrainingPatternForSetPrompt();
                HideAllSetCompletePrompts();

                TracingTimer timer = FindFirstObjectByType<TracingTimer>(FindObjectsInactive.Include);
                if (timer != null)
                {
                    if (!timer.gameObject.activeInHierarchy)
                        timer.gameObject.SetActive(true);
                    timer.CompleteGame();
                }
                else
                    Debug.LogError("PatternManager: deck cleared but TracingTimer was not found — results cannot show.");
                return;
            }

            ShowGenerated(false);
            return;
        }

        currentPattern++;

        if (currentPattern >= patterns.Length)
            currentPattern = 0;

        ShowPattern(currentPattern);
    }

    public int CurrentSetIndex
    {
        get
        {
            int index = CurrentPatternIndex;
            if (index < 0)
                index = 0;

            return Mathf.Clamp(index / PenTraceBoards.PatternsPerSet, 0, PenTraceBoards.SetCount - 1);
        }
    }

    public void ResetPatterns()
    {
        if (generateRandomPatterns)
        {
            ShowGenerated(true);
            return;
        }

        currentPattern = 0;
        ShowPattern(currentPattern);
    }

    public void CheckStars(Vector3 penPosition)
    {
        TracingTimer timer = null;

        for (int i = 0; i < stars.Count; i++)
        {
            GuideStar star = stars[i];
            if (!star.root.activeSelf || star.collected)
                continue;

            if (Vector3.Distance(penPosition, star.worldPoint) > StarReach)
                continue;

            star.collected = true;
            star.fill.enabled = true;

            if (timer == null)
                timer = FindFirstObjectByType<TracingTimer>();

            if (timer != null)
                timer.AddSeconds(2f);

            PenSounds.PlayStar();
        }
    }

    void ShowGenerated(bool newPlay)
    {
        for (int i = 0; i < patterns.Length; i++)
            patterns[i].SetActive(false);

        EnsureGeneratedGuide();
        generatedPath.transform.localPosition = new Vector3(0f, GuideSurfaceLift, 0f);
        Recipe recipe = DrawRecipe(newPlay);
        int tier = CurrentTier();
        float guideWidth = GuideWidthForActivePhase();
        StyleGeneratedGuide(guideWidth);
        FillRecipe(recipe);

        // Place on paper first so fit uses the correct board transform.
        PlaceOnCurrentSet();
        FitPointsToActivePaper();
        SnapPointsToPaperSurface();

        // HideIntroDemoPath disables this — must re-enable for live training.
        generatedPath.gameObject.SetActive(true);
        generatedPath.positionCount = generatedPoints.Count;
        generatedPath.SetPositions(generatedPoints.ToArray());

        PlaceLabel(startLabel, 0);
        PlaceLabel(endLabel, generatedPoints.Count - 1);
        if (startLabel != null)
            startLabel.gameObject.SetActive(true);
        if (endLabel != null)
            endLabel.gameObject.SetActive(true);
        PlaceStars(recipe.stars, false);

        // Phase-scaled width (Phase I wider → Phase IV narrow).
        pathManager.guideWorldWidth = guideWidth;
        pathManager.tracePath = generatedPath;
        pathManager.traceEnd = endLabel.transform;
        pathManager.ResetPattern();
        RefreshTracingHud();
        AnnounceTier(tier);
    }

    float GuideWidthForActivePhase()
    {
        return PenTracePhaseConfig.GuideWidth(activePhase);
    }

    static float GuideWidthForTier(int tier)
    {
        // Legacy helper (intro / fallback). Live training uses GuideWidthForActivePhase.
        if (tier <= 0)
            return GuideLineWidthEasy;
        if (tier == 1)
            return GuideLineWidthModerate;
        return GuideLineWidthHard;
    }

    void PlaceOnCurrentSet()
    {
        if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !PenTraceGuidedMode.IsActive)
            return;

        Countdown countdown = FindFirstObjectByType<Countdown>(FindObjectsInactive.Include);
        if (countdown == null)
            return;

        countdown.PlaceTracingArea();
        // Keep area active so GeneratedGuide (child) is visible after intro hide.
        if (countdown.tracingArea != null)
            countdown.tracingArea.SetActive(true);
    }

    void AnnounceTier(int tier)
    {
        if (PenTraceGuidedMode.IsActive || guidedLessonShell)
            return;

        int skyTier = Mathf.Clamp(activePhase - 1, 0, 2);
        BallDropSky.ApplyCurrent(skyTier);
        TracingTimer timer = FindFirstObjectByType<TracingTimer>(FindObjectsInactive.Include);
        if (timer == null || !timer.IsRunning)
            return;

        LevelVoices.PlayTier(skyTier);
    }

    void RefreshTracingHud()
    {
        TracingTimer timer = FindFirstObjectByType<TracingTimer>(FindObjectsInactive.Include);
        if (timer != null)
            timer.RefreshHud();
    }

    void EnsureGeneratedGuide()
    {
        if (generatedPath != null)
            return;

        Transform root = patterns[0].transform.parent;
        GameObject guide = new GameObject("GeneratedGuide");
        guide.transform.SetParent(root, false);
        guide.transform.localPosition = new Vector3(0f, GuideSurfaceLift, 0f);
        guide.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        guide.transform.localScale = Vector3.one;

        generatedPath = guide.AddComponent<LineRenderer>();
        StyleGeneratedGuide(GuideLineWidthEasy);

        startLabel = CreateLabel("Start");
        endLabel = CreateLabel("End");

        for (int i = 0; i < StarPool; i++)
            stars.Add(CreateStar());
    }

    void StyleGeneratedGuide(float width)
    {
        if (generatedPath == null)
            return;

        generatedPath.useWorldSpace = false;
        generatedPath.alignment = LineAlignment.View;
        generatedPath.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
        generatedPath.widthMultiplier = Mathf.Max(0.01f, width);
        generatedPath.sortingOrder = 20;
        generatedPath.numCapVertices = 8;
        generatedPath.numCornerVertices = 4;
        generatedPath.textureMode = LineTextureMode.Stretch;
        generatedPath.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        generatedPath.receiveShadows = false;

        // Material must stay white — PathManager multiplies gradient colors with mat.color.
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null)
        {
            Material mat = new Material(shader);
            mat.color = Color.white;
            generatedPath.material = mat;
        }

        generatedPath.startColor = GuideLineColor;
        generatedPath.endColor = GuideLineColor;
        Gradient solidGreen = new Gradient();
        solidGreen.SetKeys(
            new[]
            {
                new GradientColorKey(GuideLineColor, 0f),
                new GradientColorKey(GuideLineColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(1f, 0f),
                new GradientAlphaKey(1f, 1f)
            });
        generatedPath.colorGradient = solidGreen;
    }

    static TextMeshPro CreateLabel(string word)
    {
        GameObject labelObject = new GameObject(word + "Label");
        TextMeshPro label = labelObject.AddComponent<TextMeshPro>();
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LiberationSans SDF");
        if (font == null)
            font = TMP_Settings.defaultFontAsset;

        label.font = font;
        label.text = word;
        label.fontSize = 0.5f;
        label.fontStyle = FontStyles.Bold;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.black;
        label.enableWordWrapping = false;
        label.overflowMode = TextOverflowModes.Overflow;
        label.outlineWidth = 0.2f;
        label.outlineColor = Color.black;
        label.rectTransform.sizeDelta = new Vector2(0.55f, 0.22f);

        Renderer textRenderer = label.renderer;
        if (textRenderer != null)
            textRenderer.sortingOrder = 5;

        return label;
    }

    GuideStar CreateStar()
    {
        EnsureStarAssets();

        GameObject root = new GameObject("GuideStar");
        root.transform.localScale = Vector3.one * 0.08f;

        GameObject fillObject = new GameObject("Fill");
        fillObject.transform.SetParent(root.transform, false);
        MeshFilter filter = fillObject.AddComponent<MeshFilter>();
        filter.sharedMesh = starMesh;
        MeshRenderer fill = fillObject.AddComponent<MeshRenderer>();
        fill.sharedMaterial = starMaterial;
        fill.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        fill.receiveShadows = false;
        fill.sortingOrder = 21;
        fill.enabled = false;

        LineRenderer outline = root.AddComponent<LineRenderer>();
        outline.useWorldSpace = false;
        outline.loop = false;
        outline.alignment = LineAlignment.TransformZ;
        outline.widthMultiplier = 0.008f;
        outline.numCornerVertices = 2;
        outline.numCapVertices = 2;
        outline.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        outline.receiveShadows = false;
        outline.material = starMaterial;
        outline.sortingOrder = 20;
        outline.startColor = new Color(1f, 0.82f, 0.15f);
        outline.endColor = outline.startColor;
        Vector3[] outlinePoints = StarPoints(true);
        outline.positionCount = outlinePoints.Length;
        outline.SetPositions(outlinePoints);

        root.SetActive(false);

        return new GuideStar
        {
            root = root,
            fill = fill,
            collected = false,
            worldPoint = Vector3.zero
        };
    }

    static void EnsureStarAssets()
    {
        if (starMesh == null)
        {
            Vector3[] points = StarPoints(false);
            Vector3[] vertices = new Vector3[points.Length + 1];
            vertices[0] = Vector3.zero;
            for (int i = 0; i < points.Length; i++)
                vertices[i + 1] = points[i];

            int[] triangles = new int[points.Length * 3];
            for (int i = 0; i < points.Length; i++)
            {
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = i + 1;
                triangles[i * 3 + 2] = (i + 1) % points.Length + 1;
            }

            starMesh = new Mesh();
            starMesh.name = "GuideStar";
            starMesh.vertices = vertices;
            starMesh.triangles = triangles;
            starMesh.RecalculateNormals();
            starMesh.RecalculateBounds();
        }

        if (starMaterial == null)
        {
            Shader shader = Shader.Find("Sprites/Default");
            starMaterial = new Material(shader);
            starMaterial.color = new Color(1f, 0.82f, 0.15f);
        }
    }

    static Vector3[] StarPoints(bool closeLoop)
    {
        const int tips = 5;
        int count = tips * 2;
        Vector3[] points = new Vector3[closeLoop ? count + 1 : count];

        for (int i = 0; i < points.Length; i++)
        {
            int step = i % count;
            float angle = step * Mathf.PI / tips + Mathf.PI / 2f;
            float radius = step % 2 == 0 ? 0.5f : 0.22f;
            points[i] = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0f) * radius;
        }

        return points;
    }

    void PlaceLabel(TextMeshPro label, int pointIndex)
    {
        Transform guide = generatedPath.transform;
        Transform area = guide.parent.parent.parent;
        Vector3 onLine = guide.TransformPoint(generatedPoints[pointIndex]);
        Vector3 paperNormal = -area.forward;

        int neighbor = pointIndex == 0 ? 1 : pointIndex - 1;
        Vector3 outward = onLine - guide.TransformPoint(generatedPoints[neighbor]);
        if (outward.sqrMagnitude < 0.000001f)
            outward = guide.TransformDirection(Vector3.right);
        outward = Vector3.ProjectOnPlane(outward, paperNormal);
        if (outward.sqrMagnitude < 0.000001f)
            outward = Vector3.ProjectOnPlane(area.right, paperNormal);
        outward.Normalize();

        label.fontSize = 0.5f;
        label.color = Color.black;
        label.transform.SetParent(area, false);
        label.transform.localScale = Vector3.one;
        label.ForceMeshUpdate();

        // Flat on the paper. TMP faces -Z, so aim +Z into the paper (front toward reader above).
        Vector3 pageUp = Vector3.ProjectOnPlane(area.up, paperNormal);
        if (pageUp.sqrMagnitude < 0.001f)
            pageUp = Vector3.ProjectOnPlane(Vector3.forward, paperNormal);
        if (pageUp.sqrMagnitude < 0.001f)
            pageUp = Vector3.right;
        label.transform.rotation = Quaternion.LookRotation(-paperNormal.normalized, pageUp.normalized);

        Vector3 halfWidth = label.transform.TransformVector(new Vector3(label.textBounds.extents.x, 0f, 0f));
        float reach = halfWidth.magnitude + 0.012f;
        label.transform.position = onLine + paperNormal.normalized * 0.003f + outward * reach;
    }

    void FitPointsToActivePaper()
    {
        if (generatedPath == null || generatedPoints.Count == 0)
            return;

        Transform paper = PenTraceBoards.FindSet(CurrentSetIndex);
        if (paper == null)
            return;

        Transform guide = generatedPath.transform;
        Vector3 normal = PenTraceBoards.BoardNormal(paper);
        Vector3 axisA = Vector3.ProjectOnPlane(paper.right, normal);
        Vector3 axisB = Vector3.ProjectOnPlane(paper.forward, normal);
        if (axisA.sqrMagnitude < 0.001f || axisB.sqrMagnitude < 0.001f)
            return;

        axisA.Normalize();
        axisB.Normalize();

        Vector3 center = PenTraceBoards.BoardCenter(paper);
        float maxA = 0f;
        float maxB = 0f;
        for (int i = 0; i < generatedPoints.Count; i++)
        {
            Vector3 delta = guide.TransformPoint(generatedPoints[i]) - center;
            maxA = Mathf.Max(maxA, Mathf.Abs(Vector3.Dot(delta, axisA)));
            maxB = Mathf.Max(maxB, Mathf.Abs(Vector3.Dot(delta, axisB)));
        }

        // Unity cube paper: local ±0.5 scaled by lossyScale on X/Z.
        // Slightly roomier margin so Mod/Hard multi-pass paths stay fully on Set2/Set3.
        const float FitMargin = 0.88f;
        float limitA = Mathf.Abs(paper.lossyScale.x) * 0.5f * FitMargin;
        float limitB = Mathf.Abs(paper.lossyScale.z) * 0.5f * FitMargin;
        if (limitA < 0.01f || limitB < 0.01f)
            return;

        float scaleA = maxA > 0.0001f ? limitA / maxA : 1f;
        float scaleB = maxB > 0.0001f ? limitB / maxB : 1f;
        float scale = Mathf.Min(1f, Mathf.Min(scaleA, scaleB));
        if (scale >= 0.999f)
            return;

        for (int i = 0; i < generatedPoints.Count; i++)
            generatedPoints[i] *= scale;
    }

    /// <summary>
    /// Project every guide point onto the active paper plane (+ tiny lift) so Set1/2/3
    /// desk angles cannot bury segments inside the board mesh.
    /// </summary>
    void SnapPointsToPaperSurface()
    {
        if (generatedPath == null || generatedPoints.Count == 0)
            return;

        Transform paper = PenTraceBoards.FindSet(CurrentSetIndex);
        if (paper == null)
            return;

        Transform guide = generatedPath.transform;
        Vector3 normal = PenTraceBoards.BoardNormal(paper);
        Vector3 center = PenTraceBoards.BoardCenter(paper);

        for (int i = 0; i < generatedPoints.Count; i++)
        {
            Vector3 world = guide.TransformPoint(generatedPoints[i]);
            Vector3 onPlane = world - normal * Vector3.Dot(world - center, normal);
            Vector3 lifted = onPlane + normal * PaperSurfaceLift;
            generatedPoints[i] = guide.InverseTransformPoint(lifted);
        }
    }

    float LetterThickness(TextMeshPro label)
    {
        label.ForceMeshUpdate();
        float height = label.transform.TransformVector(new Vector3(0f, label.textBounds.size.y, 0f)).magnitude;
        if (height < 0.0001f)
            return pathManager.guideWorldWidth;

        return height * LetterStroke;
    }

    void PlaceStars(int count, bool even = false)
    {
        BuildWorldPath();
        PickStarDistances(count, even);

        Transform guide = generatedPath.transform;
        Transform area = guide.parent.parent.parent;
        Vector3 towardPlayer = -area.forward;
        Quaternion rotation = Quaternion.LookRotation(-towardPlayer, Vector3.up);

        for (int i = 0; i < stars.Count; i++)
        {
            GuideStar star = stars[i];
            if (i >= starDistances.Count)
            {
                star.root.SetActive(false);
                continue;
            }

            Vector3 onLine = PointAlong(starDistances[i]);
            star.collected = false;
            star.fill.enabled = false;
            star.worldPoint = onLine;
            star.root.SetActive(true);
            star.root.transform.SetParent(area, false);
            star.root.transform.localScale = Vector3.one * 0.08f;
            star.root.transform.SetPositionAndRotation(onLine + towardPlayer * 0.006f, rotation);
        }
    }

    void BuildWorldPath()
    {
        worldPoints.Clear();
        Transform guide = generatedPath.transform;

        for (int i = 0; i < generatedPoints.Count; i++)
            worldPoints.Add(guide.TransformPoint(generatedPoints[i]));
    }

    void PickStarDistances(int count, bool even = false)
    {
        starDistances.Clear();
        float total = PathLength();
        if (total < 0.05f || count <= 0)
            return;

        float margin = Mathf.Min(total * 0.15f, 0.08f);
        if (even)
        {
            for (int i = 0; i < count; i++)
            {
                float t = (i + 1f) / (count + 1f);
                starDistances.Add(Mathf.Lerp(margin, total - margin, t));
            }
            return;
        }

        float minGap = 0.12f;
        int guard = 0;

        while (starDistances.Count < count && guard < 50)
        {
            float distance = Random.Range(margin, Mathf.Max(margin + 0.01f, total - margin));
            bool clear = true;

            for (int i = 0; i < starDistances.Count; i++)
            {
                if (Mathf.Abs(starDistances[i] - distance) < minGap)
                    clear = false;
            }

            if (clear)
                starDistances.Add(distance);

            guard++;
        }

        if (starDistances.Count < count)
        {
            starDistances.Clear();
            for (int i = 0; i < count; i++)
            {
                float step = (i + 1f) / (count + 1f);
                starDistances.Add(Mathf.Lerp(margin, total - margin, step));
            }
        }
    }

    float PathLength()
    {
        float length = 0f;

        for (int i = 1; i < worldPoints.Count; i++)
            length += Vector3.Distance(worldPoints[i - 1], worldPoints[i]);

        return length;
    }

    Vector3 PointAlong(float distance)
    {
        float walked = 0f;

        for (int i = 1; i < worldPoints.Count; i++)
        {
            float segment = Vector3.Distance(worldPoints[i - 1], worldPoints[i]);
            if (walked + segment >= distance)
            {
                float t = segment <= 0.0001f ? 0f : (distance - walked) / segment;
                return Vector3.Lerp(worldPoints[i - 1], worldPoints[i], t);
            }

            walked += segment;
        }

        return worldPoints[worldPoints.Count - 1];
    }

    Recipe DrawRecipe(bool newPlay)
    {
        if (newPlay || deck.Count == 0)
        {
            BuildDeck();
            nextRecipe = 0;
        }

        return deck[nextRecipe++];
    }

    void BuildDeck()
    {
        activePhase = PenTracePhaseConfig.ActivePhase;

        List<PenTraceRecipe> set1 = new List<PenTraceRecipe>();
        List<PenTraceRecipe> set2 = new List<PenTraceRecipe>();
        List<PenTraceRecipe> set3 = new List<PenTraceRecipe>();
        PenTracePhaseConfig.BuildPhaseDeck(activePhase, set1, set2, set3);

        // Bible: 3 sets × 3 patterns/set on Desk1→Desk2→Desk3 (same scene every phase).
        easyCount = Mathf.Min(PenTraceBoards.PatternsPerSet, set1.Count);
        moderateCount = Mathf.Min(PenTraceBoards.PatternsPerSet, set2.Count);
        hardCount = Mathf.Min(PenTraceBoards.PatternsPerSet, set3.Count);

        deck.Clear();
        for (int i = 0; i < easyCount; i++)
            deck.Add(ToRecipe(set1[i]));
        for (int i = 0; i < moderateCount; i++)
            deck.Add(ToRecipe(set2[i]));
        for (int i = 0; i < hardCount; i++)
            deck.Add(ToRecipe(set3[i]));
    }

    static Recipe ToRecipe(PenTraceRecipe src)
    {
        Recipe r = new Recipe();
        r.kind = src.kind;
        r.count = src.count;
        r.amp = src.amp;
        r.span = src.span;
        r.passes = src.passes;
        r.stars = src.stars;
        return r;
    }

    public string PhaseHudLabel()
    {
        string phase = PenTracePhaseConfig.PhaseLabel(activePhase);
        int set = CurrentSetIndex + 1;
        return phase + " · Set " + set;
    }

    public int CurrentPatternIndex
    {
        get { return Mathf.Max(0, nextRecipe - 1); }
    }

    public int CurrentTier()
    {
        return TierOf(CurrentPatternIndex);
    }

    public bool HasDeck
    {
        get { return easyCount + moderateCount + hardCount > 0; }
    }

    public int TierOf(int index)
    {
        if (easyCount <= 0)
            return 0;

        if (index < easyCount)
            return 0;

        if (index < easyCount + moderateCount)
            return 1;

        return 2;
    }

    public int TierCount(int tier)
    {
        if (tier == 0)
            return easyCount;

        if (tier == 1)
            return moderateCount;

        return hardCount;
    }

    public int PatternTotal()
    {
        return easyCount + moderateCount + hardCount;
    }

    public int GuidedTraceTotal()
    {
        int total = 0;
        PenTraceGuidedBeat[] beats = PenTraceGuidedBeats.ForPhase(PenTracePhaseConfig.ActivePhase);
        for (int i = 0; i < beats.Length; i++)
        {
            if (beats[i].kind == PenTraceGuidedBeatKind.PlayerTrace)
                total++;
        }

        return Mathf.Max(1, total);
    }

    public float GuidedMinScore()
    {
        float minScore = 100f;
        PenTraceGuidedBeat[] beats = PenTraceGuidedBeats.ForPhase(PenTracePhaseConfig.ActivePhase);
        for (int i = 0; i < beats.Length; i++)
        {
            if (beats[i].kind == PenTraceGuidedBeatKind.PlayerTrace &&
                beats[i].minScore > 0f &&
                beats[i].minScore < minScore)
                minScore = beats[i].minScore;
        }

        return minScore < 100f ? minScore : 70f;
    }

    public int StarsCollected()
    {
        int count = 0;

        for (int i = 0; i < stars.Count; i++)
        {
            if (stars[i].root.activeSelf && stars[i].collected)
                count++;
        }

        return count;
    }

    public int StarsOnPattern()
    {
        int count = 0;

        for (int i = 0; i < stars.Count; i++)
        {
            if (stars[i].root.activeSelf)
                count++;
        }

        return count;
    }

    static void AddGuide(List<Recipe> group, int kind, int count, float amp, float span, int passes, int starCount)
    {
        group.Add(new Recipe { kind = kind, count = count, amp = amp, span = span, passes = passes, stars = starCount });
    }

    static void Shuffle(List<Recipe> group)
    {
        for (int i = group.Count - 1; i > 0; i--)
        {
            int swap = Random.Range(0, i + 1);
            Recipe current = group[i];
            group[i] = group[swap];
            group[swap] = current;
        }
    }

    void FillRecipe(Recipe recipe)
    {
        generatedPoints.Clear();
        float gap = Mathf.Abs(recipe.amp) * 2f + 0.1f;

        for (int pass = 0; pass < recipe.passes; pass++)
        {
            float yBase = (pass - (recipe.passes - 1) * 0.5f) * gap;
            bool reverse = pass % 2 == 1;
            float xStart = reverse ? recipe.span : -recipe.span;
            float xEnd = reverse ? -recipe.span : recipe.span;
            AppendShape(recipe, xStart, xEnd, yBase);
        }
    }

    void AppendShape(Recipe recipe, float xStart, float xEnd, float yBase)
    {
        switch (recipe.kind)
        {
            case 1:
                AddZigzag(xStart, xEnd, yBase, recipe.amp, recipe.count);
                break;
            case 3:
                AddSteps(xStart, xEnd, yBase, recipe.amp, recipe.count);
                break;
            case 4:
                AddHills(xStart, xEnd, yBase, recipe.amp);
                break;
            case 5:
                AddCorner(xStart, xEnd, yBase, recipe.amp, recipe.count);
                break;
            case 6:
                AddSlope(xStart, xEnd, yBase, recipe.amp);
                break;
            case 7:
                AddScurve(xStart, xEnd, yBase, recipe.amp);
                break;
            default:
                AddWave(xStart, xEnd, yBase, recipe.amp, recipe.count);
                break;
        }
    }

    void AddWave(float xStart, float xEnd, float yBase, float amp, int humps)
    {
        const int count = 40;
        for (int i = 0; i <= count; i++)
        {
            float t = i / (float)count;
            float x = Mathf.Lerp(xStart, xEnd, t);
            float y = yBase + Mathf.Sin(t * humps * Mathf.PI) * amp;
            AddPoint(new Vector3(x, y, 0f));
        }
    }

    void AddHills(float xStart, float xEnd, float yBase, float amp)
    {
        const int count = 40;
        for (int i = 0; i <= count; i++)
        {
            float t = i / (float)count;
            float x = Mathf.Lerp(xStart, xEnd, t);
            float wave = Mathf.Sin(t * Mathf.PI * 2f);
            float y = yBase + (wave * wave) * amp - amp * 0.5f;
            AddPoint(new Vector3(x, y, 0f));
        }
    }

    void AddZigzag(float xStart, float xEnd, float yBase, float amp, int corners)
    {
        for (int i = 0; i <= corners; i++)
        {
            float t = i / (float)corners;
            float x = Mathf.Lerp(xStart, xEnd, t);
            float y = yBase + (i % 2 == 0 ? amp : -amp);
            AddPoint(new Vector3(x, y, 0f));
        }
    }

    void AddSteps(float xStart, float xEnd, float yBase, float amp, int rises)
    {
        float yStart = yBase - amp;
        float yEnd = yBase + amp;
        AddPoint(new Vector3(xStart, yStart, 0f));

        for (int i = 0; i < rises; i++)
        {
            float x = Mathf.Lerp(xStart, xEnd, (i + 1f) / rises);
            float y = Mathf.Lerp(yStart, yEnd, i / (float)rises);
            float yNext = Mathf.Lerp(yStart, yEnd, (i + 1f) / rises);
            AddPoint(new Vector3(x, y, 0f));
            AddPoint(new Vector3(x, yNext, 0f));
        }
    }

    void AddCorner(float xStart, float xEnd, float yBase, float amp, int count)
    {
        float bend = Mathf.Lerp(xStart, xEnd, count == 0 ? 0.35f : 0.65f);
        AddPoint(new Vector3(xStart, yBase - amp, 0f));
        AddPoint(new Vector3(bend, yBase - amp, 0f));
        AddPoint(new Vector3(bend, yBase + amp, 0f));
        AddPoint(new Vector3(xEnd, yBase + amp, 0f));
    }

    void AddSlope(float xStart, float xEnd, float yBase, float amp)
    {
        AddPoint(new Vector3(xStart, yBase - amp, 0f));
        AddPoint(new Vector3(xEnd, yBase + amp, 0f));
    }

    void AddScurve(float xStart, float xEnd, float yBase, float amp)
    {
        const int count = 40;
        for (int i = 0; i <= count; i++)
        {
            float t = i / (float)count;
            float x = Mathf.Lerp(xStart, xEnd, t);
            float y = yBase + Mathf.Sin(t * Mathf.PI * 2f) * amp;
            AddPoint(new Vector3(x, y, 0f));
        }
    }

    void AddPoint(Vector3 point)
    {
        if (generatedPoints.Count > 0 && Vector3.Distance(generatedPoints[generatedPoints.Count - 1], point) < 0.004f)
            return;

        generatedPoints.Add(point);
    }
}
