/// <summary>
/// Super-Guided Reaction Light beats.
/// 1 Welcome → 2 Teach controller poke gesture (gated) → 3 Start → 4 Demo → 5 Board poke → end.
/// </summary>
public enum ReactionLightGuidedBeatKind
{
    Talk = 0,
    PlayerFlash = 1,
    HandDemo = 2,
    WaitStartButton = 3,
    WaitGesture = 4
}

public struct ReactionLightGuidedBeat
{
    public ReactionLightGuidedBeatKind kind;
    public string line;
    public ReactionLightInputNeed need;
    public bool preferLeftColumn;
    public bool preferRightColumn;
    public bool useTriggerFamilyPaint;
    public float waitAfter;
}

public static class ReactionLightGuidedBeats
{
    public static ReactionLightGuidedBeat[] ForPhase(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2: return Phase2();
            case 3: return Phase3();
            case 4: return Phase4();
            default: return Phase1();
        }
    }

    static ReactionLightGuidedBeat[] Phase1()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(1)),
            // Step 2: teach poke on hand/controller, then player must do the gesture.
            Talk(ReactionLightGuidedDialogue.TeachPoke(1)),
            Talk(ReactionLightGuidedDialogue.TryPokeGestureNow(1)),
            Gesture(ReactionLightGuidedDialogue.GestureGripOrTrigger, ReactionLightInputNeed.Any),
            // Step 3: green Start.
            Talk(ReactionLightGuidedDialogue.TeachStartButton),
            Talk(ReactionLightGuidedDialogue.PressStartNow),
            WaitStart(),
            // Step 4: cutscene-style demo (Dr. Talk only).
            HandDemo(),
            // Step 5: poke green on the board.
            Talk(ReactionLightGuidedDialogue.YourTurnPoke(1)),
            Flash(ReactionLightGuidedDialogue.PokeHerePrompt, ReactionLightInputNeed.Any),
            Talk(ReactionLightGuidedDialogue.Completion(1))
        };
    }

    static ReactionLightGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(2)),
            Talk(ReactionLightGuidedDialogue.TeachPoke(2)),
            Talk(ReactionLightGuidedDialogue.TryPokeGestureNow(2)),
            Gesture(ReactionLightGuidedDialogue.GestureGripOnly, ReactionLightInputNeed.Grip),
            Gesture(ReactionLightGuidedDialogue.GestureTriggerOnly, ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.TeachStartButton),
            Talk(ReactionLightGuidedDialogue.PressStartNow),
            WaitStart(),
            HandDemo(),
            Talk(ReactionLightGuidedDialogue.YourTurnPoke(2)),
            Flash(ReactionLightGuidedDialogue.PokeGripPrompt, ReactionLightInputNeed.Grip),
            Flash(ReactionLightGuidedDialogue.PokeTriggerPrompt, ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.Completion(2))
        };
    }

    static ReactionLightGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(3)),
            Talk(ReactionLightGuidedDialogue.TeachPoke(3)),
            Talk(ReactionLightGuidedDialogue.TryPokeGestureNow(3)),
            Gesture(ReactionLightGuidedDialogue.GestureGripOnly, ReactionLightInputNeed.Grip),
            Gesture(ReactionLightGuidedDialogue.GestureTriggerOnly, ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.TeachStartButton),
            Talk(ReactionLightGuidedDialogue.PressStartNow),
            WaitStart(),
            HandDemo(),
            Talk(ReactionLightGuidedDialogue.YourTurnPoke(3)),
            Flash(ReactionLightGuidedDialogue.PokeGripPrompt, ReactionLightInputNeed.Grip),
            Flash(ReactionLightGuidedDialogue.PokeTriggerPrompt, ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.Completion(3))
        };
    }

    static ReactionLightGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(4)),
            Talk(ReactionLightGuidedDialogue.TeachPoke(4)),
            Talk(ReactionLightGuidedDialogue.TryPokeGestureNow(4)),
            Gesture(ReactionLightGuidedDialogue.GestureGripOnly, ReactionLightInputNeed.Grip),
            Gesture(ReactionLightGuidedDialogue.GestureTriggerOnly, ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.TeachStartButton),
            Talk(ReactionLightGuidedDialogue.PressStartNow),
            WaitStart(),
            HandDemo(),
            Talk(ReactionLightGuidedDialogue.YourTurnPoke(4)),
            Flash(ReactionLightGuidedDialogue.PokeMappedPrompt, ReactionLightInputNeed.Trigger, left: true, triggerFamily: true),
            Flash(ReactionLightGuidedDialogue.PokeMappedPrompt, ReactionLightInputNeed.Grip, right: true, triggerFamily: true),
            Talk(ReactionLightGuidedDialogue.Completion(4))
        };
    }

    static ReactionLightGuidedBeat Talk(string line, float waitAfter = 0.35f)
    {
        return new ReactionLightGuidedBeat
        {
            kind = ReactionLightGuidedBeatKind.Talk,
            line = line,
            waitAfter = waitAfter
        };
    }

    static ReactionLightGuidedBeat HandDemo()
    {
        return new ReactionLightGuidedBeat
        {
            kind = ReactionLightGuidedBeatKind.HandDemo,
            waitAfter = 0.3f
        };
    }

    static ReactionLightGuidedBeat WaitStart()
    {
        return new ReactionLightGuidedBeat
        {
            kind = ReactionLightGuidedBeatKind.WaitStartButton,
            waitAfter = 0.25f
        };
    }

    static ReactionLightGuidedBeat Gesture(string line, ReactionLightInputNeed need)
    {
        return new ReactionLightGuidedBeat
        {
            kind = ReactionLightGuidedBeatKind.WaitGesture,
            line = line,
            need = need,
            waitAfter = 0.3f
        };
    }

    static ReactionLightGuidedBeat Flash(
        string line,
        ReactionLightInputNeed need,
        bool left = false,
        bool right = false,
        bool triggerFamily = true)
    {
        return new ReactionLightGuidedBeat
        {
            kind = ReactionLightGuidedBeatKind.PlayerFlash,
            line = line,
            need = need,
            preferLeftColumn = left,
            preferRightColumn = right,
            useTriggerFamilyPaint = triggerFamily,
            waitAfter = 0.35f
        };
    }
}
