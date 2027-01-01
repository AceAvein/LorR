using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// I-11: leaving a simulation returns to Mode Selection, not Home.
/// Menu.unity starts on Main_Menu; this opens Mode_Select_Window after exit.
/// </summary>
public static class ModeSelectionReturn
{
    public static bool Pending { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplyIfNeeded(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplyIfNeeded(scene);
    }

    public static void Go()
    {
        Time.timeScale = 1f;
        GamePauseMenu.IsFrozenClear();
        Pending = true;
        SceneManager.LoadScene("Menu");
    }

    static void ApplyIfNeeded(Scene scene)
    {
        if (!Pending)
            return;
        if (!scene.IsValid() || scene.name != "Menu")
            return;

        Pending = false;

        GameObject home = FindNamed("Main_Menu");
        GameObject modeSelect = FindNamed("Mode_Select_Window");
        GameObject selectPath = FindNamed("Select Guided or Simulation");
        GameObject phases = FindNamed("Phases");

        if (home != null)
            home.SetActive(false);
        if (modeSelect != null)
            modeSelect.SetActive(true);
        if (selectPath != null)
            selectPath.SetActive(false);
        if (phases != null)
            phases.SetActive(false);
    }

    static GameObject FindNamed(string objectName)
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && transforms[i].name == objectName)
                return transforms[i].gameObject;
        }

        return null;
    }
}
