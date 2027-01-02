using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class ModeSelectUI : MonoBehaviour
{
    GameObject selectPanel;
    GameObject phasePanel;
    string pendingMode;
    bool pendingGuided;
    Button[] phaseButtons;

    static readonly Color LockedColor = new Color(0.28f, 0.32f, 0.34f, 1f);
    static readonly Color OpenColor = new Color(0.12f, 0.40f, 0.42f, 1f);

    void Awake()
    {
        selectPanel = FindNamed("Select Guided or Simulation");
        if (selectPanel != null)
            selectPanel.SetActive(false);

        phasePanel = FindNamed("Phases");
        if (phasePanel != null)
            phasePanel.SetActive(false);

        WireModeButtons();
        WirePhaseButtons();
        RecolorModeButtons();
    }

    public void OnModeSelected(string sceneName)
    {
        AskPath(sceneName);
    }

    public void OnBackClicked()
    {
        if (phasePanel != null && phasePanel.activeSelf)
        {
            HidePhase();
            if (selectPanel != null)
                selectPanel.SetActive(true);
            return;
        }

        HideSelect();
        HidePhase();
        SceneManager.LoadScene("Menu");
    }

    public void OnTrainingRangeClicked()
    {
        SceneManager.LoadScene("TrainingRange");
    }

    public void OnPenTraceClicked()
    {
        AskPath("Pen Control Tracing");
    }

    public void OnReactionLightClicked()
    {
        AskPath("Reaction Light");
    }

    public void OnBallDropClicked()
    {
        AskPath("Ball Drop");
    }

    public void OnColorSortClicked()
    {
        AskPath("Color Sort");
    }

    public void OnGuidedClicked()
    {
        if (string.IsNullOrEmpty(pendingMode))
            return;

        pendingGuided = true;
        ShowPhaseSelect();
    }

    public void OnSimulationClicked()
    {
        if (string.IsNullOrEmpty(pendingMode))
            return;

        pendingGuided = false;
        ShowPhaseSelect();
    }

    void AskPath(string modeName)
    {
        pendingMode = modeName;
        pendingGuided = false;

        HidePhase();
        if (selectPanel == null)
            selectPanel = FindNamed("Select Guided or Simulation");
        if (selectPanel != null)
        {
            RecolorModeButtons();
            selectPanel.SetActive(true);
            MenuDesktopClickSupport.Apply();
        }
        else
            ShowPhaseSelect();
    }

    void ShowPhaseSelect()
    {
        HideSelect();

        if (phasePanel == null)
            phasePanel = FindNamed("Phases");

        if (phasePanel == null)
        {
            // Fallback: no phase UI — launch Phase 1.
            LaunchPhase(1);
            return;
        }

        RefreshPhaseLocks();
        phasePanel.SetActive(true);
        MenuDesktopClickSupport.Apply();
    }

    void RefreshPhaseLocks()
    {
        string profileId = ProgressionService.CurrentProfileId();
        string moduleId = ProgressionSessionContext.ModuleIdFromPendingScene(pendingMode);

        for (int phase = 1; phase <= ProgressionConfig.PhaseCount; phase++)
        {
            Button button = FindPhaseButton(phase);
            if (button == null)
                continue;

            bool unlocked = string.IsNullOrEmpty(profileId) || string.IsNullOrEmpty(moduleId)
                ? phase == 1
                : ProgressionService.IsPhaseUnlocked(profileId, moduleId, phase);

            button.interactable = unlocked;
            Image image = button.GetComponent<Image>();
            if (image != null)
                image.color = unlocked ? OpenColor : LockedColor;

            SetLockIcon(button, !unlocked);
        }

        KeepCloseWhite(phasePanel);
    }

    static void SetLockIcon(Button button, bool locked)
    {
        if (button == null)
            return;

        Transform existing = button.transform.Find("LockIcon");
        GameObject iconGo = existing != null ? existing.gameObject : null;
        if (locked && iconGo == null)
            iconGo = CreateLockIcon(button.transform);

        if (iconGo != null)
            iconGo.SetActive(locked);
    }

    static GameObject CreateLockIcon(Transform parent)
    {
        GameObject iconGo = new GameObject("LockIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        iconGo.transform.SetParent(parent, false);

        RectTransform rect = iconGo.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(1f, 0.5f);
        rect.anchorMax = new Vector2(1f, 0.5f);
        rect.pivot = new Vector2(1f, 0.5f);
        rect.anchoredPosition = new Vector2(-1.2f, 0f);
        rect.sizeDelta = new Vector2(6.4f, 6.4f);

        Image image = iconGo.GetComponent<Image>();
        image.sprite = LockSprite();
        image.color = Color.white;
        image.raycastTarget = false;
        image.preserveAspect = true;
        return iconGo;
    }

    static Sprite lockSprite;

    static Sprite LockSprite()
    {
        if (lockSprite != null)
            return lockSprite;

        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        Color clear = new Color(0f, 0f, 0f, 0f);
        Color ink = Color.white;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
                tex.SetPixel(x, y, LockPixel(x, y, size) ? ink : clear);
        }

        tex.Apply(false, true);
        lockSprite = Sprite.Create(tex, new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 100f);
        lockSprite.name = "PhaseLockIcon";
        return lockSprite;
    }

    static bool LockPixel(int x, int y, int size)
    {
        float nx = (x + 0.5f) / size;
        float ny = (y + 0.5f) / size;

        // Body
        bool body = nx >= 0.22f && nx <= 0.78f && ny >= 0.10f && ny <= 0.52f;
        bool keyhole = (nx - 0.50f) * (nx - 0.50f) + (ny - 0.34f) * (ny - 0.34f) <= 0.028f * 0.028f
                       || (nx >= 0.47f && nx <= 0.53f && ny >= 0.18f && ny <= 0.34f);
        if (body && !keyhole)
            return true;

        // Shackle
        float dx = nx - 0.50f;
        float dy = ny - 0.52f;
        float r = Mathf.Sqrt(dx * dx + dy * dy);
        bool ring = r >= 0.16f && r <= 0.26f && ny >= 0.50f;
        bool legs = ny >= 0.42f && ny <= 0.54f &&
                    ((nx >= 0.24f && nx <= 0.34f) || (nx >= 0.66f && nx <= 0.76f));
        return ring || legs;
    }

    void OnPhaseClicked(int phase)
    {
        string profileId = ProgressionService.CurrentProfileId();
        string moduleId = ProgressionSessionContext.ModuleIdFromPendingScene(pendingMode);
        string mode = pendingGuided ? ProgressionConfig.ModeGuided : ProgressionConfig.ModeUnguided;

        if (!string.IsNullOrEmpty(profileId) && !string.IsNullOrEmpty(moduleId))
        {
            if (!ProgressionService.IsPhaseUnlocked(profileId, moduleId, phase))
            {
                Debug.LogWarning("[ModeSelect] Phase " + phase + " locked for " + moduleId);
                return;
            }

            if (!pendingGuided &&
                !ProgressionService.CanPlay(profileId, moduleId, phase, mode, out _, out string blockMessage))
            {
                Debug.LogWarning("[ModeSelect] " + blockMessage);
                return;
            }

            if (!pendingGuided && GuidedFlowAssist.NeedsGuidedFirst(profileId, moduleId, phase))
            {
                Debug.Log("[ModeSelect] Phase " + phase + " needs Guided before Unguided for " + moduleId);
                pendingGuided = true;
            }
        }

        LaunchPhase(phase);
    }

    void LaunchPhase(int phase)
    {
        string moduleId = ProgressionSessionContext.ModuleIdFromPendingScene(pendingMode);
        string mode = pendingGuided ? ProgressionConfig.ModeGuided : ProgressionConfig.ModeUnguided;
        ProgressionSessionContext.Set(moduleId, mode, phase);

        // Guided: separate Scene Guided file, content copied from Simulation.
        string sceneName = pendingGuided
            ? ModuleScenes.GuidedSceneFromPending(pendingMode)
            : pendingMode;
        HideSelect();
        HidePhase();
        SceneManager.LoadScene(sceneName);
    }

    void HideSelect()
    {
        if (selectPanel != null)
            selectPanel.SetActive(false);
    }

    void HidePhase()
    {
        if (phasePanel != null)
            phasePanel.SetActive(false);
    }

    void WireModeButtons()
    {
        if (selectPanel == null)
            return;

        Button[] buttons = selectPanel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            string name = buttons[i].gameObject.name;
            if (name == "Guided")
            {
                buttons[i].onClick.RemoveListener(OnGuidedClicked);
                buttons[i].onClick.AddListener(OnGuidedClicked);
            }
            else if (name == "Simulation")
            {
                buttons[i].onClick.RemoveListener(OnSimulationClicked);
                buttons[i].onClick.AddListener(OnSimulationClicked);
            }
        }
    }

    void RecolorModeButtons()
    {
        if (selectPanel == null)
            return;

        Button[] buttons = selectPanel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null)
                continue;

            string name = buttons[i].gameObject.name;
            Image image = buttons[i].GetComponent<Image>();
            if (image == null)
                continue;

            if (name == "Guided" || name == "Simulation")
                image.color = OpenColor;
            else if (name == "Close")
                image.color = Color.white;
        }
    }

    static void KeepCloseWhite(GameObject panel)
    {
        if (panel == null)
            return;

        Button[] buttons = panel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] == null || buttons[i].gameObject.name != "Close")
                continue;

            Image image = buttons[i].GetComponent<Image>();
            if (image != null)
                image.color = Color.white;
        }
    }

    void WirePhaseButtons()
    {
        if (phasePanel == null)
            return;

        phaseButtons = phasePanel.GetComponentsInChildren<Button>(true);
        for (int phase = 1; phase <= ProgressionConfig.PhaseCount; phase++)
        {
            Button button = FindPhaseButton(phase);
            if (button == null)
                continue;

            int captured = phase;
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(() => OnPhaseClicked(captured));
        }
    }

    Button FindPhaseButton(int phase)
    {
        if (phasePanel == null)
            return null;

        string target = "Phase " + phase;
        Button[] buttons = phasePanel.GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            if (buttons[i] != null && buttons[i].gameObject.name == target)
                return buttons[i];
        }

        return null;
    }

    static GameObject FindNamed(string objectName)
    {
        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name == objectName)
                return transforms[i].gameObject;
        }

        return null;
    }
}
