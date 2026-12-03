using UnityEngine;

/// <summary>
/// Development Stage toggle for LorR-VR.
/// ON  → skip all module cutscenes + Rivera dialogue (straight to gameplay).
/// OFF → normal intros / dialogue / cutscenes.
/// Toggle via menu LorR → Dev Stage, or set <see cref="DevelopmentStage"/>.
/// </summary>
public static class LorRDevSettings
{
    const string PrefKey = "LorR.DevelopmentStage";
    static bool? cached;

    /// <summary>When true, cutscenes and dialogue are skipped.</summary>
    public static bool DevelopmentStage
    {
        get
        {
            if (cached == null)
                cached = PlayerPrefs.GetInt(PrefKey, 0) != 0; // default OFF (full cutscenes)
            return cached.Value;
        }
        set
        {
            cached = value;
            PlayerPrefs.SetInt(PrefKey, value ? 1 : 0);
            PlayerPrefs.Save();
            Debug.Log("[LorRDevSettings] Development Stage " + (value ? "ON (cutscenes/dialogue off)" : "OFF (cutscenes/dialogue on)"));
        }
    }

    public static bool SkipCutscenesAndDialogue => DevelopmentStage;
}
