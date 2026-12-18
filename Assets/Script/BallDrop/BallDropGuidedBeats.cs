/// <summary>
/// Super-Guided Ball Drop beats.
/// Phase I: welcome → Grip gesture → Start → demo → catch → end (no Simulation play).
/// </summary>
public enum BallDropGuidedBeatKind
{
    Talk = 0,
    PlayerCatch = 1,
    HandDemo = 2,
    WaitStartButton = 3,
    WaitGesture = 4
}

public struct BallDropGuidedBeat
{
    public BallDropGuidedBeatKind kind;
    public string line;
    public BallDropKind ballKind;
    public BallDropAction action;
    public float fallSpeed;
    public ReactionLightInputNeed gestureNeed;
    public float waitAfter;
}

public static class BallDropGuidedBeats
{
    public static BallDropGuidedBeat[] ForPhase(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2: return Phase2Legacy();
            case 3: return Phase3Legacy();
            case 4: return Phase4Legacy();
            default: return Phase1();
        }
    }

    /// <summary>Phase I Super Guided — same skeleton as Reaction Light Guided.</summary>
    static BallDropGuidedBeat[] Phase1()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(1)),
            Talk(BallDropGuidedDialogue.TeachCatch(1)),
            Talk(BallDropGuidedDialogue.TryCatchGestureNow(1)),
            Gesture(BallDropGuidedDialogue.GestureHoldGrip, ReactionLightInputNeed.Grip),
            Talk(BallDropGuidedDialogue.TeachStartButton),
            Talk(BallDropGuidedDialogue.PressStartNow),
            WaitStart(),
            HandDemo(),
            Talk(BallDropGuidedDialogue.YourTurnCatch(1)),
            Catch(BallDropGuidedDialogue.CatchHerePrompt, BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.0f),
            Talk(BallDropGuidedDialogue.Completion(1))
        };
    }

    // Phase II–IV keep prior teaching beats until Super Guided is ported per phase.
    static BallDropGuidedBeat[] Phase2Legacy()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(2)),
            Talk(BallDropGuidedDialogue.NonDominant),
            Talk(BallDropGuidedDialogue.DemoGrip(1.5f)),
            Catch(BallDropGuidedDialogue.YourTurnGrip, BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.5f),
            Talk(BallDropGuidedDialogue.Completion(2))
        };
    }

    static BallDropGuidedBeat[] Phase3Legacy()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(3)),
            Talk(BallDropGuidedDialogue.DemoTypes),
            Catch(BallDropGuidedDialogue.TypePractice, BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.4f),
            Catch(BallDropGuidedDialogue.TypePractice, BallDropKind.Baseball, BallDropAction.CatchTrigger, 1.6f),
            Catch(BallDropGuidedDialogue.TypePractice, BallDropKind.Football, BallDropAction.Deflect, 1.6f),
            Talk(BallDropGuidedDialogue.Completion(3))
        };
    }

    static BallDropGuidedBeat[] Phase4Legacy()
    {
        return new[]
        {
            Talk(BallDropGuidedDialogue.Welcome(4)),
            Talk(BallDropGuidedDialogue.DualDemo),
            Catch(BallDropGuidedDialogue.DualPractice, BallDropKind.VolleyballBasketball, BallDropAction.CatchGrip, 1.8f),
            Catch(BallDropGuidedDialogue.DualPractice, BallDropKind.Baseball, BallDropAction.CatchTrigger, 1.8f),
            Catch(BallDropGuidedDialogue.DualPractice, BallDropKind.Football, BallDropAction.Deflect, 1.8f),
            Talk(BallDropGuidedDialogue.Completion(4))
        };
    }

    static BallDropGuidedBeat Talk(string line, float waitAfter = 0.35f)
    {
        return new BallDropGuidedBeat
        {
            kind = BallDropGuidedBeatKind.Talk,
            line = line,
            waitAfter = waitAfter
        };
    }

    static BallDropGuidedBeat HandDemo()
    {
        return new BallDropGuidedBeat
        {
            kind = BallDropGuidedBeatKind.HandDemo,
            waitAfter = 0.3f
        };
    }

    static BallDropGuidedBeat WaitStart()
    {
        return new BallDropGuidedBeat
        {
            kind = BallDropGuidedBeatKind.WaitStartButton,
            waitAfter = 0.25f
        };
    }

    static BallDropGuidedBeat Gesture(string line, ReactionLightInputNeed need)
    {
        return new BallDropGuidedBeat
        {
            kind = BallDropGuidedBeatKind.WaitGesture,
            line = line,
            gestureNeed = need,
            waitAfter = 0.3f
        };
    }

    static BallDropGuidedBeat Catch(string line, BallDropKind kind, BallDropAction action, float speed)
    {
        return new BallDropGuidedBeat
        {
            kind = BallDropGuidedBeatKind.PlayerCatch,
            line = line,
            ballKind = kind,
            action = action,
            fallSpeed = speed,
            waitAfter = 0.4f
        };
    }
}
