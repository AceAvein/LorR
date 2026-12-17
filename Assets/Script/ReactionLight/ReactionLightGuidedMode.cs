using UnityEngine.SceneManagement;

/// <summary>
/// Reaction Light Guided — Guided scene is a Simulation copy; mode from ProgressionSessionContext.
/// </summary>
public static class ReactionLightGuidedMode
{
    public static bool IsActive
    {
        get
        {
            if (!ProgressionConfig.IsGuided(ProgressionSessionContext.SelectedMode))
                return ModuleScenes.IsGuided(SceneManager.GetActiveScene().name)
                       && ModuleScenes.IsReactionLight(SceneManager.GetActiveScene().name);

            if (!string.IsNullOrEmpty(ProgressionSessionContext.SelectedModuleId) &&
                ProgressionSessionContext.SelectedModuleId != ProgressionConfig.ReactionLight)
                return false;

            return ModuleScenes.IsReactionLight(SceneManager.GetActiveScene().name);
        }
    }

    public static int ActivePhase => ReactionLightPhaseConfig.ActivePhase;
}
