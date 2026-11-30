/// <summary>Step-by-step Guided beats for Pen Trace Phase I–IV.</summary>
public enum PenTraceGuidedBeatKind
{
    Talk = 0,
    TriggerDemo = 1,
    PlayerTrace = 2
}

public struct PenTraceGuidedBeat
{
    public PenTraceGuidedBeatKind kind;
    public string line;
    public int recipeKind;
    public int recipeCount;
    public float amp;
    public float span;
    public int passes;
    public int stars;
    public float minScore;
    public float waitAfter;
}

public static class PenTraceGuidedBeats
{
    public static PenTraceGuidedBeat[] ForPhase(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2: return Phase2();
            case 3: return Phase3();
            case 4: return Phase4();
            default: return Phase1();
        }
    }

    static PenTraceGuidedBeat[] Phase1()
    {
        return new[]
        {
            Talk(PenTraceGuidedDialogue.Welcome(1)),
            Talk(PenTraceGuidedDialogue.NonDominant),
            Trigger(PenTraceGuidedDialogue.DemoTrigger),
            Trace(PenTraceGuidedDialogue.YourTurnStraight, kind: 6, count: 0, amp: 0f, span: 0.22f, passes: 1, minScore: 65f),
            Trace(PenTraceGuidedDialogue.YourTurnCurve, kind: 0, count: 1, amp: 0.08f, span: 0.22f, passes: 1, minScore: 65f),
            Talk(PenTraceGuidedDialogue.Completion(1))
        };
    }

    static PenTraceGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(PenTraceGuidedDialogue.Welcome(2)),
            Talk(PenTraceGuidedDialogue.NonDominant),
            Trigger(PenTraceGuidedDialogue.DemoCurve),
            Trace(PenTraceGuidedDialogue.YourTurnCorner, kind: 5, count: 1, amp: 0.10f, span: 0.28f, passes: 1, minScore: 70f),
            Trace(PenTraceGuidedDialogue.YourTurnScurve, kind: 7, count: 1, amp: 0.12f, span: 0.30f, passes: 1, minScore: 70f),
            Talk(PenTraceGuidedDialogue.Completion(2))
        };
    }

    static PenTraceGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(PenTraceGuidedDialogue.Welcome(3)),
            Talk(PenTraceGuidedDialogue.NonDominant),
            Trigger(PenTraceGuidedDialogue.DemoMulti),
            Trace(PenTraceGuidedDialogue.YourTurnMulti, kind: 1, count: 4, amp: 0.10f, span: 0.32f, passes: 2, minScore: 70f),
            Talk(PenTraceGuidedDialogue.Completion(3))
        };
    }

    static PenTraceGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(PenTraceGuidedDialogue.Welcome(4)),
            Talk(PenTraceGuidedDialogue.NonDominant),
            Trigger(PenTraceGuidedDialogue.DemoTight),
            Trace(PenTraceGuidedDialogue.YourTurnTight, kind: 7, count: 1, amp: 0.04f, span: 0.30f, passes: 2, minScore: 75f),
            Talk(PenTraceGuidedDialogue.Completion(4))
        };
    }

    static PenTraceGuidedBeat Talk(string line, float waitAfter = 0.4f)
    {
        return new PenTraceGuidedBeat
        {
            kind = PenTraceGuidedBeatKind.Talk,
            line = line,
            waitAfter = waitAfter
        };
    }

    static PenTraceGuidedBeat Trigger(string line)
    {
        return new PenTraceGuidedBeat
        {
            kind = PenTraceGuidedBeatKind.TriggerDemo,
            line = line,
            waitAfter = 0.35f
        };
    }

    static PenTraceGuidedBeat Trace(
        string line,
        int kind,
        int count,
        float amp,
        float span,
        int passes,
        float minScore)
    {
        return new PenTraceGuidedBeat
        {
            kind = PenTraceGuidedBeatKind.PlayerTrace,
            line = line,
            recipeKind = kind,
            recipeCount = count,
            amp = amp,
            span = span,
            passes = passes,
            stars = 0,
            minScore = minScore,
            waitAfter = 0.45f
        };
    }
}
