/// <summary>
/// Flow + Dialogue Pen Trace Guided: intro → controller → pen demo → practice → completion.
/// Phase II–IV use harder curved paths.
/// </summary>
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
            case 2: return CurvePhase(2, kind: 5, count: 1, amp: 0.10f, span: 0.28f, passes: 1, minScore: 70f);
            case 3: return CurvePhase(3, kind: 1, count: 4, amp: 0.10f, span: 0.32f, passes: 2, minScore: 70f);
            case 4: return CurvePhase(4, kind: 7, count: 1, amp: 0.04f, span: 0.30f, passes: 2, minScore: 75f);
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
            Trace(PenTraceGuidedDialogue.StraightPractice, kind: 6, count: 0, amp: 0f, span: 0.22f, passes: 1, minScore: 65f),
            Trace(PenTraceGuidedDialogue.CurvePractice, kind: 0, count: 1, amp: 0.08f, span: 0.22f, passes: 1, minScore: 65f),
            Talk(PenTraceGuidedDialogue.Completion(1))
        };
    }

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
