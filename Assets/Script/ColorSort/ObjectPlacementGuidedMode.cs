using UnityEngine.SceneManagement;

/// <summary>
/// Color Sort / Object Placement Guided run detection.
/// Guided uses a Scene Guided copy of the Simulation scene; mode comes from ProgressionSessionContext.
/// </summary>
public static class ObjectPlacementGuidedMode
{
    public static bool IsActive
    {
        get
        {
            if (!ProgressionConfig.IsGuided(ProgressionSessionContext.SelectedMode))
                return ModuleScenes.IsGuided(SceneManager.GetActiveScene().name)
                       && ModuleScenes.IsColorSort(SceneManager.GetActiveScene().name);

            if (!string.IsNullOrEmpty(ProgressionSessionContext.SelectedModuleId) &&
                ProgressionSessionContext.SelectedModuleId != ProgressionConfig.ObjectPlacement)
                return false;

            return ModuleScenes.IsColorSort(SceneManager.GetActiveScene().name);
        }
    }

    public static int ActivePhase => ObjectPlacementPhaseConfig.ActivePhase;
}
