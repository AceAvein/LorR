using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ResultsScreen buttons.
/// Guided end (bible): Proceed Simulation (same phase) | Retry Guided | Exit.
/// Unguided: Try Again | Exit.
/// </summary>
public class ResultsNav : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Hook()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Attach(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Attach(scene);
    }

    static void Attach(Scene scene)
    {
        if (!scene.IsValid())
            return;

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform[] transforms = roots[i].GetComponentsInChildren<Transform>(true);
            for (int t = 0; t < transforms.Length; t++)
            {
                if (transforms[t].name != "ResultsScreen" && transforms[t].name != "TimesUpScreen")
                    continue;

                if (transforms[t].GetComponent<ResultsNav>() == null)
                    transforms[t].gameObject.AddComponent<ResultsNav>();
            }
        }
    }

    void Awake()
    {
        bool guided = IsGuidedSession();
        Button[] buttons = GetComponentsInChildren<Button>(true);
        for (int i = 0; i < buttons.Length; i++)
        {
            Button btn = buttons[i];
            if (btn == null)
                continue;

            string key = Key(btn.gameObject.name);
            btn.onClick.RemoveAllListeners();
            StyleReadableLabel(btn);

            if (IsExitKey(key))
            {
                SetButtonLabel(btn, "Back to Mode Selection");
                FitExitButton(btn);
                btn.onClick.AddListener(Exit);
                continue;
            }

            if (guided)
            {
                if (IsRetryGuidedKey(key))
                {
                    btn.onClick.AddListener(RetryGuided);
                }
                else if (IsProceedKey(key) || IsTryAgainKey(key) || key == "resume")
                {
                    // Scene may already say "Simulation" — do not overwrite label.
                    btn.onClick.AddListener(ProceedSimulation);
                }
            }
            else if (IsTryAgainKey(key) || key == "resume" || IsProceedKey(key))
            {
                SetButtonLabel(btn, "Try Again");
                btn.onClick.AddListener(TryAgain);
            }
        }
    }

    static bool IsGuidedSession()
    {
        if (ProgressionConfig.IsGuided(ProgressionSessionContext.SelectedMode))
            return true;
        if (ReactionLightGuidedMode.IsActive)
            return true;
        if (BallDropGuidedMode.IsActive)
            return true;
        if (ObjectPlacementGuidedMode.IsActive)
            return true;
        if (PenTraceGuidedMode.IsActive)
            return true;
        return false;
    }

    static bool IsExitKey(string key) =>
        key == "exit" || key == "menu" || key == "quit" || key == "btnexit" || key.EndsWith("exit");

    static bool IsTryAgainKey(string key) =>
        key == "tryagain" || key == "retry" || key == "again";

    static bool IsRetryGuidedKey(string key) =>
        key == "retryguided" || key == "retrytutorial" || key == "trytutorialagain";

    static bool IsProceedKey(string key) =>
        key == "proceed" || key == "proceedsimulation" || key == "continue" ||
        key == "next" || key == "simulation" || key == "continuesimulation";

    /// <summary>Reload current Simulation as Unguided, keeping the same phase.</summary>
    public void ProceedSimulation()
    {
        Time.timeScale = 1f;
        int phase = ProgressionConfig.ClampPhase(ProgressionSessionContext.SelectedPhase);
        string moduleId = ProgressionSessionContext.SelectedModuleId;
        if (string.IsNullOrEmpty(moduleId))
            moduleId = ProgressionSessionContext.ModuleIdFromPendingScene(SceneManager.GetActiveScene().name);

        ProgressionSessionContext.Set(moduleId, ProgressionConfig.ModeUnguided, phase);
        string sceneName = ModuleScenes.SimulationSceneName(moduleId);
        if (string.IsNullOrEmpty(sceneName))
            sceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(sceneName);
    }

    /// <summary>Reload Guided scene, same phase.</summary>
    public void RetryGuided()
    {
        Time.timeScale = 1f;
        int phase = ProgressionConfig.ClampPhase(ProgressionSessionContext.SelectedPhase);
        string moduleId = ProgressionSessionContext.SelectedModuleId;
        if (string.IsNullOrEmpty(moduleId))
            moduleId = ProgressionSessionContext.ModuleIdFromPendingScene(SceneManager.GetActiveScene().name);

        ProgressionSessionContext.Set(moduleId, ProgressionConfig.ModeGuided, phase);
        string sceneName = ModuleScenes.GuidedSceneName(moduleId);
        if (string.IsNullOrEmpty(sceneName))
            sceneName = SceneManager.GetActiveScene().name;
        SceneManager.LoadScene(sceneName);
    }

    public void TryAgain()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    public void Exit()
    {
        Time.timeScale = 1f;
        ModeSelectionReturn.Go();
    }

    static void FitExitButton(Button btn)
    {
        if (btn == null)
            return;

        RectTransform rt = btn.transform as RectTransform;
        if (rt != null && rt.sizeDelta.x < 210f)
            rt.sizeDelta = new Vector2(210f, Mathf.Max(rt.sizeDelta.y, 42f));

        TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.enableAutoSizing = true;
            tmp.fontSizeMin = 16f;
            tmp.fontSizeMax = 28f;
            tmp.textWrappingMode = TextWrappingModes.Normal;
        }
    }

    static void SetButtonLabel(Button btn, string label)
    {
        if (btn == null || string.IsNullOrEmpty(label))
            return;

        TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmp != null)
        {
            tmp.text = label;
            StyleReadableLabel(btn);
            return;
        }

        Text legacy = btn.GetComponentInChildren<Text>(true);
        if (legacy != null)
        {
            legacy.text = label;
            legacy.color = Color.black;
            legacy.fontStyle = FontStyle.Bold;
        }
    }

    static void StyleReadableLabel(Button btn)
    {
        if (btn == null)
            return;

        TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
        if (tmp == null)
            return;

        tmp.color = Color.black;
        tmp.fontStyle = FontStyles.Bold;
        if (tmp.fontSize < 28f)
            tmp.fontSize = 28f;
    }

    static string Key(string name)
    {
        return name.Replace(" ", "").Replace("_", "").ToLowerInvariant();
    }
}
