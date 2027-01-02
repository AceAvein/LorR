using UnityEngine;

/// <summary>
/// Flow + Dialogue §6D: Guidance Summary is NPC corrections + retries.
/// Counts stay separate from accuracy scoring.
/// </summary>
public static class GuidedFlowAssist
{
    public static int Corrections { get; private set; }
    public static int Retries { get; private set; }

    public const string FinalNpcLine =
        "This training session is now complete. Your performance data has been saved. Keep practicing to improve your non-dominant-hand skills. See you next session!";

    public const string WrongDominantHand =
        "That is your dominant-hand controller. Please switch to the highlighted controller before continuing.";

    public static void Reset()
    {
        Corrections = 0;
        Retries = 0;
    }

    public static void NoteCorrection()
    {
        Corrections++;
    }

    public static void NoteRetry()
    {
        Retries++;
    }

    public static string GuidanceSummaryText()
    {
        return "Guidance Summary — NPC corrections: " + Corrections +
               "   Retries: " + Retries;
    }

    public static string WithFinalLine(string summary)
    {
        if (string.IsNullOrEmpty(summary))
            return FinalNpcLine;
        return summary + "\n" + FinalNpcLine;
    }

    public static void SaveGuidedCompletion(string moduleId, int phase)
    {
        string profileId = ProgressionService.CurrentProfileId();
        if (string.IsNullOrEmpty(profileId) || string.IsNullOrEmpty(moduleId))
            return;

        PlayerPrefs.SetInt(CompletionKey(profileId, moduleId, phase), 1);
        PlayerPrefs.Save();
    }

    public static bool HasCompleted(string profileId, string moduleId, int phase)
    {
        if (string.IsNullOrEmpty(profileId) || string.IsNullOrEmpty(moduleId))
            return false;

        return PlayerPrefs.GetInt(CompletionKey(profileId, moduleId, phase), 0) == 1;
    }

    /// <summary>
    /// III-02: Unguided starts only after Guided when that phase needs new-mechanic teaching.
    /// Speed-only phases skip the Guided requirement.
    /// </summary>
    public static bool NeedsGuidedFirst(string profileId, string moduleId, int phase)
    {
        if (string.IsNullOrEmpty(profileId) || string.IsNullOrEmpty(moduleId))
            return false;

        return ProgressionConfig.RequiresGuidedBeforeUnguided(moduleId, phase)
               && !HasCompleted(profileId, moduleId, phase);
    }

    public static string ModeForUnguidedLaunch(string profileId, string moduleId, int phase)
    {
        return NeedsGuidedFirst(profileId, moduleId, phase)
            ? ProgressionConfig.ModeGuided
            : ProgressionConfig.ModeUnguided;
    }

    public static string SceneForUnguidedLaunch(string profileId, string moduleId, int phase)
    {
        return ModuleScenes.SceneForMode(moduleId, ModeForUnguidedLaunch(profileId, moduleId, phase));
    }

    static string CompletionKey(string profileId, string moduleId, int phase)
    {
        return "LorR.GuidedComplete." + profileId + "." + moduleId + "." +
               ProgressionConfig.ClampPhase(phase);
    }
}
