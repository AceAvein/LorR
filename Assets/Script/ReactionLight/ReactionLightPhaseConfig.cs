using UnityEngine;

/// <summary>
/// Reaction Light Phase I–IV (same scene / 3 set rooms).
/// Phase picks flash interval, set duration, and Trigger/Grip mapping.
/// Unguided set times stay 30 / 45 / 60 / 90 s × 3. Guided does not run this timed Practice Set.
/// </summary>
public enum ReactionLightInputNeed
{
    Any = 0,
    Trigger = 1,
    Grip = 2
}

public enum ReactionLightRuleMode
{
    /// <summary>Phase I: single target, any valid poke.</summary>
    SingleBasic = 0,
    /// <summary>Phase II: Color A=Trigger, Color B=Grip.</summary>
    TwoColor = 1,
    /// <summary>Phase III: random Trigger/Grip per flash.</summary>
    MultiAssign = 2,
    /// <summary>Phase IV: color + left/right position → input.</summary>
    ColorPosition = 3
}

public struct ReactionLightPhaseSettings
{
    public int phase;
    public float flashIntervalSec;
    public int setCount;
    public float setDurationSec;
    public ReactionLightRuleMode mode;
    public string label;
}

public static class ReactionLightPhaseConfig
{
    public static int ActivePhase =>
        ProgressionConfig.ClampPhase(ProgressionSessionContext.SelectedPhase);

    public static ReactionLightPhaseSettings Get(int phase)
    {
        phase = ProgressionConfig.ClampPhase(phase);
        switch (phase)
        {
            case 2:
                return new ReactionLightPhaseSettings
                {
                    phase = 2,
                    flashIntervalSec = 1.5f,
                    setCount = 3,
                    setDurationSec = 45f,
                    mode = ReactionLightRuleMode.TwoColor,
                    label = "Phase II"
                };
            case 3:
                return new ReactionLightPhaseSettings
                {
                    phase = 3,
                    flashIntervalSec = 0.8f,
                    setCount = 3,
                    setDurationSec = 60f,
                    mode = ReactionLightRuleMode.MultiAssign,
                    label = "Phase III"
                };
            case 4:
                return new ReactionLightPhaseSettings
                {
                    phase = 4,
                    flashIntervalSec = 0.5f,
                    setCount = 3,
                    setDurationSec = 90f,
                    mode = ReactionLightRuleMode.ColorPosition,
                    label = "Phase IV"
                };
            default:
                return new ReactionLightPhaseSettings
                {
                    phase = 1,
                    flashIntervalSec = 3.0f,
                    setCount = 3,
                    setDurationSec = 30f,
                    mode = ReactionLightRuleMode.SingleBasic,
                    label = "Phase I"
                };
        }
    }

    public static string PhaseLabel(int phase) => Get(phase).label;

    public static float TotalRoundSeconds(ReactionLightPhaseSettings s) =>
        s.setCount * s.setDurationSec;

    /// <summary>
    /// Phase IV mapping (Green/Blue only; red is idle/error):
    /// Blue+Left=Trigger, Blue+Right=Grip, Green+Left=Grip, Green+Right=Trigger.
    /// <paramref name="useBlueFamily"/> true = Blue family; false = Green family.
    /// </summary>
    public static ReactionLightInputNeed ResolveColorPosition(bool useBlueFamily, bool leftSide)
    {
        if (useBlueFamily)
            return leftSide ? ReactionLightInputNeed.Trigger : ReactionLightInputNeed.Grip;
        return leftSide ? ReactionLightInputNeed.Grip : ReactionLightInputNeed.Trigger;
    }

    public static string InputHint(ReactionLightInputNeed need)
    {
        switch (need)
        {
            case ReactionLightInputNeed.Trigger: return "TRIGGER";
            case ReactionLightInputNeed.Grip: return "GRIP";
            default: return "POKE";
        }
    }
}
