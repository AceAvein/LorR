/// <summary>Step-by-step Guided beats for Ball Drop Phase I–IV.</summary>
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
            Talk(BallDropGuidedDialogue.DemoGrip(1.0f)),
            Catch(BallDropGuidedDialogue.YourTurnGrip, BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.0f),
            Catch("One more Grip catch. Stay ready for the drop.", BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.0f),
            Talk(BallDropGuidedDialogue.Completion(1))
        };
    }

    static BallDropGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(2)),
            Talk(BallDropGuidedDialogue.DemoGrip(1.5f)),
            Catch(BallDropGuidedDialogue.YourTurnGrip, BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.5f),
            Catch("Faster drop again — Grip catch.", BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.5f),
            Talk(BallDropGuidedDialogue.Completion(2))
        };
    }

    static BallDropGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(3)),
            Talk(BallDropGuidedDialogue.DemoTypes),
            Catch(BallDropGuidedDialogue.YourTurnType(BallDropAction.CatchGrip),
                BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.6f),
            Catch(BallDropGuidedDialogue.YourTurnType(BallDropAction.CatchTrigger),
                BallDropKind.Baseball, BallDropAction.CatchTrigger, 1.6f),
            Catch(BallDropGuidedDialogue.YourTurnType(BallDropAction.Deflect),
                BallDropKind.Football, BallDropAction.Deflect, 1.6f),
            Talk(BallDropGuidedDialogue.Completion(3))
        };
    }

    static BallDropGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(4)),
            Talk(BallDropGuidedDialogue.DemoTypes),
            Catch(BallDropGuidedDialogue.YourTurnType(BallDropAction.CatchGrip),
                BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.8f),
            Catch(BallDropGuidedDialogue.YourTurnType(BallDropAction.CatchTrigger),
                BallDropKind.Baseball, BallDropAction.CatchTrigger, 1.8f),
            Catch(BallDropGuidedDialogue.YourTurnType(BallDropAction.Deflect),
                BallDropKind.Football, BallDropAction.Deflect, 1.8f),
            Talk(BallDropGuidedDialogue.Completion(4))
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
