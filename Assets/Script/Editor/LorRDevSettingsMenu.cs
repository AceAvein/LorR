#if UNITY_EDITOR
using UnityEditor;

public static class LorRDevSettingsMenu
{
    const string EnablePath = "LorR/Dev Stage/Enable (skip cutscenes & dialogue)";
    const string DisablePath = "LorR/Dev Stage/Disable (full cutscenes & dialogue)";
    const string ForceOffOnceKey = "LorR.DevStageForcedOff_20260304";

    [InitializeOnLoadMethod]
    static void ApplyRequestedOffOnce()
    {
        // One-shot: honor "development stage off" without fighting later Enable toggles.
        if (EditorPrefs.GetBool(ForceOffOnceKey, false))
            return;
        LorRDevSettings.DevelopmentStage = false;
        EditorPrefs.SetBool(ForceOffOnceKey, true);
    }

    [MenuItem(EnablePath, false, 10)]
    static void EnableDevStage()
    {
        LorRDevSettings.DevelopmentStage = true;
    }

    [MenuItem(EnablePath, true)]
    static bool EnableDevStageValidate()
    {
        Menu.SetChecked(EnablePath, LorRDevSettings.DevelopmentStage);
        return true;
    }

    [MenuItem(DisablePath, false, 11)]
    static void DisableDevStage()
    {
        LorRDevSettings.DevelopmentStage = false;
    }

    [MenuItem(DisablePath, true)]
    static bool DisableDevStageValidate()
    {
        Menu.SetChecked(DisablePath, !LorRDevSettings.DevelopmentStage);
        return true;
    }
}
#endif
