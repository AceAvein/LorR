/// <summary>
/// Uniform Guided format: spoon-feed → short test → practice set.
/// Phase I = Grip basics. Phase II–IV = NEW skill only.
/// </summary>
public enum BallDropGuidedBeatKind
{
    Talk = 0,
    PlayerCatch = 1
}

public struct BallDropGuidedBeat
{
    public BallDropGuidedBeatKind kind;
    public string line;
    public BallDropKind ballKind;
    public BallDropAction action;
    public float fallSpeed;
    public float waitAfter;
}

public static class BallDropGuidedBeats
{
    public static BallDropGuidedBeat[] ForPhase(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2: return Phase2();
            case 3: return Phase3();
            case 4: return Phase4();
            default: return Phase1();
        }
    }

    static BallDropGuidedBeat[] Phase1()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(1)),
            Talk(BallDropGuidedDialogue.NonDominant),
            Talk(BallDropGuidedDialogue.SpoonFeedIntro),
            Talk(BallDropGuidedDialogue.DemoGrip(1.0f)),
            Talk("Spoon-feed: 1) Watch the drop. 2) Move under the ball. 3) Hold Grip to catch."),
            Catch("Do it with me: move in → hold Grip → catch.", BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.0f),
            Talk(BallDropGuidedDialogue.TestIntro),
            Catch("Test: Grip catch this ball.", BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.0f),
            Talk(BallDropGuidedDialogue.PracticeHandoff(1))
        };
    }

    static BallDropGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(2)),
            Talk(BallDropGuidedDialogue.SpoonFeedIntro),
            Talk(BallDropGuidedDialogue.DemoFaster),
            Talk("Spoon-feed (faster): prepare early → move in → Grip on contact."),
            Catch("Do it with me: faster drop → Grip catch.", BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.5f),
            Talk(BallDropGuidedDialogue.TestIntro),
            Catch("Test: faster Grip catch.", BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.5f),
            Talk(BallDropGuidedDialogue.PracticeHandoff(2))
        };
    }

    static BallDropGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(3)),
            Talk(BallDropGuidedDialogue.SpoonFeedIntro),
            Talk(BallDropGuidedDialogue.DemoTypesNew),
            Talk("Spoon-feed Baseball: 1) See baseball. 2) Hold TRIGGER. 3) Pinch-catch."),
            Catch("Do it with me: baseball → TRIGGER pinch.", BallDropKind.Baseball, BallDropAction.CatchTrigger, 1.6f),
            Talk("Spoon-feed Football: 1) See football. 2) Hold GRIP. 3) Swing to deflect — do not catch."),
            Catch("Do it with me: football → GRIP + swing deflect.", BallDropKind.Football, BallDropAction.Deflect, 1.6f),
            Talk(BallDropGuidedDialogue.TestIntro),
            Catch("Test: baseball → TRIGGER pinch.", BallDropKind.Baseball, BallDropAction.CatchTrigger, 1.6f),
            Catch("Test: football → GRIP + swing deflect.", BallDropKind.Football, BallDropAction.Deflect, 1.6f),
            Talk(BallDropGuidedDialogue.PracticeHandoff(3))
        };
    }

    static BallDropGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(4)),
            Talk(BallDropGuidedDialogue.SpoonFeedIntro),
            Talk(BallDropGuidedDialogue.DemoFasterTypes),
            Talk("Spoon-feed at higher speed: baseball → TRIGGER pinch."),
            Catch("Do it with me (faster): baseball → TRIGGER.", BallDropKind.Baseball, BallDropAction.CatchTrigger, 1.8f),
            Talk("Spoon-feed at higher speed: football → GRIP + swing deflect."),
            Catch("Do it with me (faster): football → deflect.", BallDropKind.Football, BallDropAction.Deflect, 1.8f),
            Talk(BallDropGuidedDialogue.TestIntro),
            Catch("Test (faster): baseball → TRIGGER.", BallDropKind.Baseball, BallDropAction.CatchTrigger, 1.8f),
            Catch("Test (faster): football → deflect.", BallDropKind.Football, BallDropAction.Deflect, 1.8f),
            Talk(BallDropGuidedDialogue.PracticeHandoff(4))
        };
    }

    static BallDropGuidedBeat Talk(string line, float waitAfter = 0.4f)
    {
        return new BallDropGuidedBeat
        {
            kind = BallDropGuidedBeatKind.Talk,
            line = line,
            waitAfter = waitAfter
        };
    }

    static BallDropGuidedBeat Catch(
        string line,
        BallDropKind kind,
        BallDropAction action,
        float speed)
    {
        return new BallDropGuidedBeat
        {
            kind = BallDropGuidedBeatKind.PlayerCatch,
            line = line,
            ballKind = kind,
            action = action,
            fallSpeed = speed,
            waitAfter = 0.5f
        };
    }
}
