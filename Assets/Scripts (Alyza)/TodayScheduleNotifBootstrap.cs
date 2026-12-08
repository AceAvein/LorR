using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Spawns / shows Today's schedule notif on Menu boot and when the active profile changes.
/// </summary>
public static class TodayScheduleNotifBootstrap
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryBoot(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryBoot(scene);
    }

    static void TryBoot(Scene scene)
    {
        if (!scene.IsValid() || scene.name != "Menu")
            return;

        // Prefer scene-baked TodayScheduleNotif (editable in Hierarchy).
        TodayScheduleNotifUI ui = Object.FindFirstObjectByType<TodayScheduleNotifUI>(FindObjectsInactive.Include);
        if (ui == null)
            ui = TodayScheduleNotifUI.EnsureInScene();
        if (ui == null)
            return;

        ui.gameObject.SetActive(true);

        // Delay so ProfileManager can restore current profile / Firebase settle.
        ui.StartCoroutine(ShowWhenReady(ui));
    }

    static IEnumerator ShowWhenReady(TodayScheduleNotifUI ui)
    {
        // Wait a couple frames + short settle for profile restore.
        yield return null;
        yield return null;

        float until = Time.realtimeSinceStartup + 1.25f;
        while (Time.realtimeSinceStartup < until)
        {
            if (ProfileManager.Instance != null &&
                ProfileManager.Instance.Profiles != null &&
                ProfileManager.Instance.Profiles.Count > 0 &&
                ProfileManager.Instance.CurrentProfile != null &&
                !string.IsNullOrEmpty(ProfileManager.Instance.CurrentProfile.id))
                break;
            yield return null;
        }

        if (ui == null)
            yield break;

        // Fresh install / no selected player → keep hidden.
        ui.TryShowOnMenuBoot();
    }
}
