using UnityEngine.SceneManagement;

/// <summary>
/// Ball Drop Guided run detection — same Simulation scene; mode from ProgressionSessionContext.
/// </summary>
public static class BallDropGuidedMode
{
    public static bool IsActive
    {
        get
        {
            if (!ProgressionConfig.IsGuided(ProgressionSessionContext.SelectedMode))
                return ModuleScenes.IsGuided(SceneManager.GetActiveScene().name)
                       && ModuleScenes.IsBallDrop(SceneManager.GetActiveScene().name);

            if (!string.IsNullOrEmpty(ProgressionSessionContext.SelectedModuleId) &&
                ProgressionSessionContext.SelectedModuleId != ProgressionConfig.BallDrop)
                return false;

            return ModuleScenes.IsBallDrop(SceneManager.GetActiveScene().name);
        }
    }

    public static int ActivePhase => BallDropPhaseConfig.ActivePhase;
}
