using UnityEngine.SceneManagement;

/// <summary>
/// Pen Trace Guided — Guided scene is a Simulation copy; mode from ProgressionSessionContext.
/// </summary>
public static class PenTraceGuidedMode
{
    public static bool IsActive
    {
        get
        {
            if (!ProgressionConfig.IsGuided(ProgressionSessionContext.SelectedMode))
                return ModuleScenes.IsGuided(SceneManager.GetActiveScene().name)
                       && ModuleScenes.IsPenTrace(SceneManager.GetActiveScene().name);

            if (!string.IsNullOrEmpty(ProgressionSessionContext.SelectedModuleId) &&
                ProgressionSessionContext.SelectedModuleId != ProgressionConfig.PenTrace)
                return false;

            return ModuleScenes.IsPenTrace(SceneManager.GetActiveScene().name);
        }
    }

    public static int ActivePhase => PenTracePhaseConfig.ActivePhase;
}
