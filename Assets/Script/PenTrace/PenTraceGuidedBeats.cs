/// <summary>
/// Super-Guided Pen Trace beats.
/// Phase I: welcome → pen-select demo → approach Table 1 → draw demo → pick pen → gated perfect trace → results.
/// No Start button. Guided never starts Simulation practice.
/// </summary>
public enum PenTraceGuidedBeatKind
{
    Talk = 0,
    TriggerDemo = 1, // legacy Phase II–IV
    PlayerTrace = 2,
    PenSelectDemo = 3,
    WaitNearTable = 4,
    DrawDemo = 5,
    WaitPenPickup = 6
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
            case 2: return CurvePhase(2, kind: 5, count: 1, amp: 0.10f, span: 0.28f, passes: 1, minScore: 70f);
            case 3: return CurvePhase(3, kind: 1, count: 4, amp: 0.10f, span: 0.32f, passes: 2, minScore: 70f);
            case 4: return CurvePhase(4, kind: 7, count: 1, amp: 0.04f, span: 0.30f, passes: 2, minScore: 75f);
            default: return Phase1();
        }
    }

    /// <summary>Phase I Super Guided — no Start; walk to Table 1 before draw demo.</summary>
    static PenTraceGuidedBeat[] Phase1()
    {
        return new[]
        {
            Talk(PenTraceGuidedDialogue.Welcome(1)),
            PenSelectDemo(),
            Talk(PenTraceGuidedDialogue.ApproachTable1),
            WaitTable(),
            Talk(PenTraceGuidedDialogue.AtTableReady),
            DrawDemo(),
            Talk(PenTraceGuidedDialogue.PickAnyPen),
            WaitPen(),
            Talk(PenTraceGuidedDialogue.YourTurnDraw),
            // Straight path — high accuracy required ("perfect").
            Trace(PenTraceGuidedDialogue.TraceHerePrompt, kind: 6, count: 0, amp: 0f, span: 0.22f, passes: 1, minScore: 85f),
            Talk(PenTraceGuidedDialogue.Completion(1))
        };
    }

    // Phase II–IV keep prior teaching beats until Super Guided is ported per phase.
    static PenTraceGuidedBeat[] CurvePhase(int phase, int kind, int count, float amp, float span, int passes, float minScore)
    {
        return new[]
        {
            Talk(PenTraceGuidedDialogue.Welcome(phase)),
            Talk(PenTraceGuidedDialogue.NonDominant),
            Trigger(PenTraceGuidedDialogue.DemoTrigger),
            Trace(PenTraceGuidedDialogue.CurvePractice, kind, count, amp, span, passes, minScore),
            Talk(PenTraceGuidedDialogue.Completion(phase))
        };
    }

    static PenTraceGuidedBeat Talk(string line, float waitAfter = 0.35f)
    {
        return new PenTraceGuidedBeat
        {
            kind = PenTraceGuidedBeatKind.Talk,
            line = line,
            waitAfter = waitAfter
        };
    }

    static PenTraceGuidedBeat PenSelectDemo()
    {
        return new PenTraceGuidedBeat
        {
            kind = PenTraceGuidedBeatKind.PenSelectDemo,
            waitAfter = 0.3f
        };
    }

    static PenTraceGuidedBeat WaitTable()
    {
        return new PenTraceGuidedBeat
        {
            kind = PenTraceGuidedBeatKind.WaitNearTable,
            waitAfter = 0.25f
        };
    }

    static PenTraceGuidedBeat DrawDemo()
    {
        return new PenTraceGuidedBeat
        {
            kind = PenTraceGuidedBeatKind.DrawDemo,
            waitAfter = 0.3f
        };
    }

    static PenTraceGuidedBeat WaitPen()
    {
        return new PenTraceGuidedBeat
        {
            kind = PenTraceGuidedBeatKind.WaitPenPickup,
            waitAfter = 0.25f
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
            waitAfter = 0.4f
        };
    }
}
