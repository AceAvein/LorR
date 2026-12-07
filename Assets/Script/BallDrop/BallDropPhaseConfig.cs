using UnityEngine;

/// <summary>
/// Ball Drop Phase I–IV (same scene, dynamic).
/// Team override: formal Unguided Phase I baseline is included.
/// </summary>
public enum BallDropAction
{
    CatchGrip = 0,
    CatchTrigger = 1,
    Deflect = 2
}

public enum BallDropKind
{
    AnyCatch = 0,
    VolleyballBasketball = 1,
    Baseball = 2,
    Football = 3
}

public struct BallDropPhaseSettings
{
    public int phase;
    public int setCount;
    public int trialsPerSet;
    public int totalBalls;
    public float fallSpeedMin;
    public float fallSpeedMax;
    public float spawnIntervalMin;
    public float spawnIntervalMax;
    public bool useBallTypeRules;
    public bool useDistractor;
    public float timeLimitSec;
}

public static class BallDropPhaseConfig
{
    public static int ActivePhase =>
        ProgressionConfig.ClampPhase(ProgressionSessionContext.SelectedPhase);

    public static BallDropPhaseSettings Get(int phase)
    {
        phase = ProgressionConfig.ClampPhase(phase);
        switch (phase)
        {
            case 2:
                return new BallDropPhaseSettings
                {
                    phase = 2,
                    setCount = 3,
                    trialsPerSet = 10,
                    totalBalls = 30,
                    fallSpeedMin = 1.5f,
                    fallSpeedMax = 1.5f,
                    spawnIntervalMin = 1.8f,
                    spawnIntervalMax = 2.6f,
                    useBallTypeRules = false,
                    useDistractor = false,
                    timeLimitSec = 90f
                };
            case 3:
                return new BallDropPhaseSettings
                {
                    phase = 3,
                    setCount = 3,
                    trialsPerSet = 12,
                    totalBalls = 36,
                    fallSpeedMin = 1.2f,
                    fallSpeedMax = 2.2f,
                    spawnIntervalMin = 1.4f,
                    spawnIntervalMax = 2.4f,
                    useBallTypeRules = true,
                    useDistractor = false,
                    timeLimitSec = 110f
                };
            case 4:
                return new BallDropPhaseSettings
                {
                    phase = 4,
                    setCount = 3,
                    trialsPerSet = 15,
                    totalBalls = 45,
                    fallSpeedMin = 1.5f,
                    fallSpeedMax = 2.5f,
                    spawnIntervalMin = 1.2f,
                    spawnIntervalMax = 2.2f,
                    useBallTypeRules = true,
                    useDistractor = false,
                    timeLimitSec = 140f
                };
            default:
                // Phase I baseline (team override)
                return new BallDropPhaseSettings
                {
                    phase = 1,
                    setCount = 3,
                    trialsPerSet = 10,
                    totalBalls = 30,
                    fallSpeedMin = 1.0f,
                    fallSpeedMax = 1.0f,
                    spawnIntervalMin = 2.2f,
                    spawnIntervalMax = 3.0f,
                    useBallTypeRules = false,
                    useDistractor = false,
                    timeLimitSec = 90f
                };
        }
    }

    public static string PhaseLabel(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 1: return "Phase I";
            case 2: return "Phase II";
            case 3: return "Phase III";
            case 4: return "Phase IV";
            default: return "Phase " + phase;
        }
    }

    public static BallDropKind ClassifyTemplateName(string name)
    {
        if (string.IsNullOrEmpty(name))
            return BallDropKind.AnyCatch;

        string n = name.ToLowerInvariant();
        if (n.Contains("baseball"))
            return BallDropKind.Baseball;
        if (n.Contains("football") || n.Contains("american"))
            return BallDropKind.Football;
        if (n.Contains("volleyball") || n.Contains("basketball") || n.Contains("soccer") || n.Contains("beach"))
            return BallDropKind.VolleyballBasketball;
        return BallDropKind.AnyCatch;
    }

    public static BallDropAction ActionFor(int phase, BallDropKind kind, bool useBallTypeRules)
    {
        if (!useBallTypeRules)
            return BallDropAction.CatchGrip;

        switch (kind)
        {
            case BallDropKind.Baseball:
                return BallDropAction.CatchTrigger;
            case BallDropKind.Football:
                return BallDropAction.Deflect;
            case BallDropKind.VolleyballBasketball:
                return BallDropAction.CatchGrip;
            default:
                // Unmapped balls: rotate by spawn index via caller, default grip catch.
                return BallDropAction.CatchGrip;
        }
    }

    public static string ActionHint(BallDropAction action)
    {
        switch (action)
        {
            case BallDropAction.CatchTrigger: return "PINCH · TRIGGER";
            case BallDropAction.Deflect: return "DEFLECT · GRIP+SWING";
            default: return "CATCH · GRIP";
        }
    }

    public static bool NameMatchesKind(string ballName, BallDropKind kind)
    {
        BallDropKind actual = ClassifyTemplateName(ballName);
        if (kind == BallDropKind.AnyCatch)
            return true;
        return actual == kind;
    }
}
