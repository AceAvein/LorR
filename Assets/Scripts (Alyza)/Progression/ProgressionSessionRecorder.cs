using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Bridge from module results screens → ProgressionService.
/// Uses current module phase; Guided saves but does not unlock.
/// </summary>
public static class ProgressionSessionRecorder
{
    static bool discardUnfinishedGuided;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (ModuleScenes.IsPlayModule(scene.name))
            discardUnfinishedGuided = false;
    }

    /// <summary>I-10: Guided pause Exit leaves with no session record.</summary>
    public static void DiscardUnfinishedGuided()
    {
        discardUnfinishedGuided = true;
    }

    public static void Record(string moduleId, float primaryScore, Dictionary<string, object> metrics = null)
    {
        if (discardUnfinishedGuided)
        {
            discardUnfinishedGuided = false;
            UnityEngine.Debug.Log("[Progression] Guided exit: no record saved.");
            return;
        }

        string profileId = ProgressionService.CurrentProfileId();
        if (string.IsNullOrEmpty(profileId))
            return;

        // Prefer phase chosen on the Menu phase canvas; fall back to module currentPhase.
        int phase = ProgressionSessionContext.SelectedPhase;
        if (!string.IsNullOrEmpty(ProgressionSessionContext.SelectedModuleId) &&
            ProgressionSessionContext.SelectedModuleId == moduleId)
        {
            phase = ProgressionConfig.ClampPhase(ProgressionSessionContext.SelectedPhase);
        }
        else
        {
            ModuleProgress module = ProgressionService.GetModule(profileId, moduleId);
            phase = module != null ? ProgressionConfig.ClampPhase(module.currentPhase) : 1;
        }

        // Prefer menu SelectedMode (same-scene Guided), fall back to Guided* scene names.
        string mode = ProgressionConfig.IsGuided(ProgressionSessionContext.SelectedMode)
            ? ProgressionConfig.ModeGuided
            : (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name)
                ? ProgressionConfig.ModeGuided
                : ProgressionConfig.ModeUnguided);

        // Pre-check Simulation day lock (Manila) so logs are clear when blocked.
        if (ProgressionConfig.IsUnguided(mode) &&
            !ProgressionService.CanPlay(profileId, moduleId, phase, mode, out _, out string blockMessage))
        {
            UnityEngine.Debug.LogWarning("[Progression] Blocked: " + blockMessage);
            return;
        }

        if (ProgressionConfig.IsGuided(mode))
            GuidedFlowAssist.SaveGuidedCompletion(moduleId, phase);

        ProgressionService.RecordSession(
            profileId,
            moduleId,
            phase,
            mode,
            primaryScore,
            metrics,
            out string message,
            out bool unlocked);

        if (!string.IsNullOrEmpty(message))
            UnityEngine.Debug.Log("[Progression] " + message + (unlocked ? " (unlocked next phase)" : string.Empty));
    }
}
