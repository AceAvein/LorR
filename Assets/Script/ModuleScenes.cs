public static class ModuleScenes
{
    public static bool IsPenTrace(string name)
    {
        return name == "PenControlTracing"
            || name == "Pen Control Tracing"
            || name == "Guided Pen Control Tracing";
    }

    public static bool IsBallDrop(string name)
    {
        return name == "Ball Drop"
            || name == "Guided Ball Drop"
            || name == "BallDrop_HalfwayTest";
    }

    public static bool IsColorSort(string name)
    {
        return name == "ColorSort"
            || name == "Color Sort"
            || name == "Guided Color Sort";
    }

    public static bool IsReactionLight(string name)
    {
        return name == "ReactionLight"
            || name == "Reaction Light"
            || name == "Guided Reaction Light"
            || name == "09_ReactionLight";
    }

    public static bool IsPlayModule(string name)
    {
        return IsPenTrace(name) || IsBallDrop(name) || IsColorSort(name) || IsReactionLight(name);
    }

    public static bool IsGuided(string name)
    {
        return !string.IsNullOrEmpty(name) && name.StartsWith("Guided ");
    }

    public static string SimulationSceneName(string moduleId)
    {
        if (moduleId == ProgressionConfig.PenTrace)
            return "Pen Control Tracing";
        if (moduleId == ProgressionConfig.ReactionLight)
            return "Reaction Light";
        if (moduleId == ProgressionConfig.BallDrop)
            return "Ball Drop";
        if (moduleId == ProgressionConfig.ObjectPlacement)
            return "Color Sort";
        return null;
    }

    public static string GuidedSceneName(string moduleId)
    {
        string sim = SimulationSceneName(moduleId);
        return string.IsNullOrEmpty(sim) ? null : ("Guided " + sim);
    }

    /// <summary>Guided loads the Scene Guided copy of the Simulation scene.</summary>
    public static string SceneForMode(string moduleId, string mode)
    {
        return ProgressionConfig.IsGuided(mode)
            ? GuidedSceneName(moduleId)
            : SimulationSceneName(moduleId);
    }

    public static string GuidedSceneFromPending(string pendingMode)
    {
        if (string.IsNullOrEmpty(pendingMode))
            return pendingMode;
        if (IsGuided(pendingMode))
            return pendingMode;
        return "Guided " + pendingMode;
    }
}
