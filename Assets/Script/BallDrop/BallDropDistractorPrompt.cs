using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// Flow Phase IV Ball Drop: visual button prompt while intercepting.
/// </summary>
public class BallDropDistractorPrompt : MonoBehaviour
{
    public static BallDropDistractorPrompt Instance { get; private set; }

    const float LifetimeSec = 2.2f;
    const float GapMin = 1.4f;
    const float GapMax = 2.6f;

    GameObject canvasRoot;
    Button button;
    float hideAt;
    float nextShowAt;
    bool live;
    public int Hits { get; private set; }
    public int Misses { get; private set; }
    public bool Live => live;
    public bool LastHit { get; private set; }
    public bool LastMissed { get; private set; }

    public static BallDropDistractorPrompt Ensure()
    {
        if (Instance != null)
            return Instance;

        GameObject host = new GameObject("BallDropDistractorPrompt");
        return host.AddComponent<BallDropDistractorPrompt>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Hits = 0;
        Misses = 0;
        BuildUi();
        Hide();
        nextShowAt = Time.time + 1.2f;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        if (GamePauseMenu.IsFrozen)
            return;

        BallDropRound round = BallDropRound.Instance;
        bool active = round != null && round.IsRunning &&
                      BallDropPhaseConfig.Get(BallDropPhaseConfig.ActivePhase).useDistractor;

        if (!active)
        {
            if (live)
                Hide();
            return;
        }

        if (live && Time.time >= hideAt)
        {
            Misses++;
            LastMissed = true;
            LastHit = false;
            Hide();
            nextShowAt = Time.time + Random.Range(GapMin, GapMax);
            return;
        }

        if (!live && Time.time >= nextShowAt)
            Show();
    }

    public void ResetCounts()
    {
        Hits = 0;
        Misses = 0;
        LastHit = false;
        LastMissed = false;
    }

    public void ArmTutorialPrompt()
    {
        LastHit = false;
        LastMissed = false;
        Show();
    }

    public void Hide()
    {
        live = false;
        if (canvasRoot != null)
            canvasRoot.SetActive(false);
    }

    void Show()
    {
        PlaceInFront();
        live = true;
        hideAt = Time.time + LifetimeSec;
        if (canvasRoot != null)
            canvasRoot.SetActive(true);
    }

    void OnPromptPressed()
    {
        if (!live)
            return;

        Hits++;
        LastHit = true;
        LastMissed = false;
        Hide();
        nextShowAt = Time.time + Random.Range(GapMin, GapMax);
    }

    void PlaceInFront()
    {
        Camera cam = Camera.main;
        if (cam == null || canvasRoot == null)
            return;

        Transform t = canvasRoot.transform;
        t.position = cam.transform.position + cam.transform.forward * 1.15f + cam.transform.up * -0.05f;
        t.rotation = Quaternion.LookRotation(t.position - cam.transform.position, Vector3.up);
    }

    void BuildUi()
    {
        canvasRoot = new GameObject("DistractorCanvas", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(TrackedDeviceGraphicRaycaster));
        canvasRoot.transform.SetParent(transform, false);
        Canvas canvas = canvasRoot.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.worldCamera = Camera.main;
        RectTransform rootRt = canvasRoot.GetComponent<RectTransform>();
        rootRt.sizeDelta = new Vector2(280f, 140f);
        canvasRoot.transform.localScale = Vector3.one * 0.0018f;

        GameObject btnGo = new GameObject("PromptButton", typeof(RectTransform), typeof(CanvasRenderer),
            typeof(Image), typeof(Button));
        btnGo.transform.SetParent(canvasRoot.transform, false);
        RectTransform btnRt = btnGo.GetComponent<RectTransform>();
        btnRt.anchorMin = Vector2.zero;
        btnRt.anchorMax = Vector2.one;
        btnRt.offsetMin = Vector2.zero;
        btnRt.offsetMax = Vector2.zero;
        Image img = btnGo.GetComponent<Image>();
        img.color = new Color(0.15f, 0.72f, 0.42f, 0.95f);
        button = btnGo.GetComponent<Button>();
        button.onClick.AddListener(OnPromptPressed);

        GameObject labelGo = new GameObject("Label", typeof(RectTransform), typeof(CanvasRenderer),
            typeof(TextMeshProUGUI));
        labelGo.transform.SetParent(btnGo.transform, false);
        RectTransform labelRt = labelGo.GetComponent<RectTransform>();
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;
        TextMeshProUGUI label = labelGo.GetComponent<TextMeshProUGUI>();
        label.text = "PRESS";
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 48f;
        label.color = Color.white;
        label.raycastTarget = false;
    }
}
