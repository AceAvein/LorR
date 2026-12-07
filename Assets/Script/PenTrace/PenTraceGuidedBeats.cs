/// <summary>
/// Uniform Guided format: spoon-feed → short test → practice set.
/// Phase I = Trigger + easy paths. Phase II–IV = NEW pattern difficulty only.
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
            Talk(PenTraceGuidedDialogue.SpoonFeedIntro),
            Trigger(PenTraceGuidedDialogue.DemoTrigger),
            Talk("Spoon-feed: 1) Hold TRIGGER. 2) Start at Start. 3) Stay on the green line. 4) Finish at End."),
            Trace("Do it with me: straight path — hold TRIGGER Start → End.", kind: 6, count: 0, amp: 0f, span: 0.22f, passes: 1, minScore: 65f),
            Talk("Spoon-feed curve: same steps — slow down on the bend."),
            Trace("Do it with me: gentle curve — hold TRIGGER Start → End.", kind: 0, count: 1, amp: 0.08f, span: 0.22f, passes: 1, minScore: 65f),
            Talk(PenTraceGuidedDialogue.TestIntro),
            Trace("Test: straight path.", kind: 6, count: 0, amp: 0f, span: 0.22f, passes: 1, minScore: 65f),
            Talk(PenTraceGuidedDialogue.PracticeHandoff(1))
        };
    }

    static PenTraceGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(PenTraceGuidedDialogue.Welcome(2)),
            Talk(PenTraceGuidedDialogue.SpoonFeedIntro),
            Talk(PenTraceGuidedDialogue.DemoCurve),
            Talk("Spoon-feed corner: slow at the bend, stay centered in the narrower guide."),
            Trace("Do it with me: corner path.", kind: 5, count: 1, amp: 0.10f, span: 0.28f, passes: 1, minScore: 70f),
            Talk("Spoon-feed S-curve: smooth motion, stay inside the guide."),
            Trace("Do it with me: S-curve.", kind: 7, count: 1, amp: 0.12f, span: 0.30f, passes: 1, minScore: 70f),
            Talk(PenTraceGuidedDialogue.TestIntro),
            Trace("Test: corner path.", kind: 5, count: 1, amp: 0.10f, span: 0.28f, passes: 1, minScore: 70f),
            Talk(PenTraceGuidedDialogue.PracticeHandoff(2))
        };
    }

    static PenTraceGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(PenTraceGuidedDialogue.Welcome(3)),
            Talk(PenTraceGuidedDialogue.SpoonFeedIntro),
            Talk(PenTraceGuidedDialogue.DemoMulti),
            Talk("Spoon-feed multi-pass: finish every pass before you release TRIGGER."),
            Trace("Do it with me: multidirectional path — finish every pass.", kind: 1, count: 4, amp: 0.10f, span: 0.32f, passes: 2, minScore: 70f),
            Talk(PenTraceGuidedDialogue.TestIntro),
            Trace("Test: multidirectional path — finish every pass.", kind: 1, count: 4, amp: 0.10f, span: 0.32f, passes: 2, minScore: 70f),
            Talk(PenTraceGuidedDialogue.PracticeHandoff(3))
        };
    }

    static PenTraceGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(PenTraceGuidedDialogue.Welcome(4)),
            Talk(PenTraceGuidedDialogue.SpoonFeedIntro),
            Talk(PenTraceGuidedDialogue.DemoTight),
            Talk("Spoon-feed tight guide: move slowly, stay centered — small errors add up."),
            Trace("Do it with me: tight complex path.", kind: 7, count: 1, amp: 0.04f, span: 0.30f, passes: 2, minScore: 75f),
            Talk(PenTraceGuidedDialogue.TestIntro),
            Trace("Test: tight complex path.", kind: 7, count: 1, amp: 0.04f, span: 0.30f, passes: 2, minScore: 75f),
            Talk(PenTraceGuidedDialogue.PracticeHandoff(4))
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
