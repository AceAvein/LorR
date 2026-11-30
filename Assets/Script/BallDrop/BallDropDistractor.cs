using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Phase IV secondary task: a quick poke button appears in front of the player.
/// Exact distractor type is a protocol gap — poke button is the approved alternative.
/// </summary>
[DisallowMultipleComponent]
public class BallDropDistractor : MonoBehaviour
{
    public static BallDropDistractor Instance { get; private set; }

    public int promptsShown { get; private set; }
    public int promptsHit { get; private set; }
    public int promptsMissed { get; private set; }

    GameObject panel;
    Button button;
    TMP_Text label;
    float hideAt;
    bool armed;
    bool running;

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Begin()
    {
        running = true;
        promptsShown = 0;
        promptsHit = 0;
        promptsMissed = 0;
        EnsureUi();
        CancelInvoke();
        InvokeRepeating(nameof(MaybeShow), 3.5f, 6.5f);
    }

    public void Stop()
    {
        running = false;
        CancelInvoke();
        if (armed)
        {
            promptsMissed++;
            armed = false;
        }

        if (panel != null)
            panel.SetActive(false);
    }

    void Update()
    {
        if (!running || !armed)
            return;

        if (Time.time < hideAt)
            return;

        armed = false;
        promptsMissed++;
        if (panel != null)
            panel.SetActive(false);
    }

    /// <summary>Guided lesson: force a prompt immediately.</summary>
    public void ForceShowPrompt()
    {
        if (!running)
            Begin();
        ShowPromptNow();
    }

    void MaybeShow()
    {
        if (!running || GamePauseMenu.IsFrozen || armed)
            return;
        if (Random.value > 0.55f)
            return;

        ShowPromptNow();
    }

    void ShowPromptNow()
    {
        EnsureUi();
        PlaceInFront();
        panel.SetActive(true);
        if (label != null)
            label.text = "TAP!";
        armed = true;
        promptsShown++;
        hideAt = Time.time + 2.4f;
    }

    void OnHit()
    {
        if (!armed)
            return;

        armed = false;
        promptsHit++;
        if (panel != null)
            panel.SetActive(false);
        BallDropSounds.PlayCatch();
    }

    void EnsureUi()
    {
        if (panel != null)
            return;

        panel = new GameObject("BallDropDistractorPanel", typeof(RectTransform));
        Canvas canvas = panel.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        panel.AddComponent<CanvasScaler>();
        panel.AddComponent<GraphicRaycaster>();

        RectTransform root = panel.GetComponent<RectTransform>();
        root.sizeDelta = new Vector2(220f, 120f);
        root.localScale = Vector3.one * 0.0022f;

        GameObject btnGo = new GameObject("DistractorButton", typeof(RectTransform));
        btnGo.transform.SetParent(panel.transform, false);
        Image img = btnGo.AddComponent<Image>();
        img.color = new Color(0.95f, 0.45f, 0.15f, 0.95f);
        button = btnGo.AddComponent<Button>();
        button.onClick.AddListener(OnHit);

        RectTransform br = btnGo.GetComponent<RectTransform>();
        br.anchorMin = Vector2.zero;
        br.anchorMax = Vector2.one;
        br.offsetMin = Vector2.zero;
        br.offsetMax = Vector2.zero;

        GameObject textGo = new GameObject("Label", typeof(RectTransform));
        textGo.transform.SetParent(btnGo.transform, false);
        label = textGo.AddComponent<TextMeshProUGUI>();
        label.alignment = TextAlignmentOptions.Center;
        label.fontSize = 48;
        label.text = "TAP!";
        label.color = Color.white;
        RectTransform tr = textGo.GetComponent<RectTransform>();
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = Vector2.zero;
        tr.offsetMax = Vector2.zero;

        // XR poke / near interaction support when available.
        if (btnGo.GetComponent<XRSimpleInteractable>() == null)
        {
            var simple = btnGo.AddComponent<XRSimpleInteractable>();
            simple.selectEntered.AddListener(_ => OnHit());
        }

        BoxCollider col = btnGo.AddComponent<BoxCollider>();
        col.size = new Vector3(220f, 120f, 8f);
        col.isTrigger = true;

        panel.SetActive(false);
    }

    void PlaceInFront()
    {
        Camera cam = Camera.main;
        if (cam == null || panel == null)
            return;

        Transform t = panel.transform;
        t.position = cam.transform.position + cam.transform.forward * 0.85f + cam.transform.up * 0.05f;
        t.rotation = Quaternion.LookRotation(t.position - cam.transform.position, Vector3.up);
    }
}
