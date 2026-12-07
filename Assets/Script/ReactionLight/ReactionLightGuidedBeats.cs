/// <summary>Step-by-step Guided beats for Reaction Light Phase I–IV.</summary>
public enum ReactionLightGuidedBeatKind
{
    Talk = 0,
    PlayerFlash = 1
}

public struct ReactionLightGuidedBeat
{
    public ReactionLightGuidedBeatKind kind;
    public string line;
    public ReactionLightInputNeed need;
    public bool preferLeftColumn;
    public bool preferRightColumn;
    /// <summary>Phase IV: true = Blue family paint; false = Green family paint.</summary>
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
            Talk(ReactionLightGuidedDialogue.NonDominant),
            Talk(ReactionLightGuidedDialogue.DemoBasic),
            Flash(ReactionLightGuidedDialogue.YourTurnBasic, ReactionLightInputNeed.Any),
            Flash("One more. Hit the active light with Grip or Trigger.", ReactionLightInputNeed.Any),
            Talk(ReactionLightGuidedDialogue.Completion(1))
        };
    }

    static ReactionLightGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(2)),
            Talk(ReactionLightGuidedDialogue.DemoTwoColor),
            Flash(ReactionLightGuidedDialogue.YourTurnTrigger, ReactionLightInputNeed.Trigger),
            Flash(ReactionLightGuidedDialogue.YourTurnGrip, ReactionLightInputNeed.Grip),
            Talk(ReactionLightGuidedDialogue.Completion(2))
        };
    }

    static ReactionLightGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(3)),
            Talk(ReactionLightGuidedDialogue.DemoMulti),
            Flash(ReactionLightGuidedDialogue.YourTurnTrigger, ReactionLightInputNeed.Trigger),
            Flash(ReactionLightGuidedDialogue.YourTurnGrip, ReactionLightInputNeed.Grip),
            Talk(ReactionLightGuidedDialogue.Completion(3))
        };
    }

    static ReactionLightGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(4)),
            Talk(ReactionLightGuidedDialogue.DemoColorPosition),
            // Blue+Left → Trigger
            Flash(ReactionLightGuidedDialogue.YourTurnMapped("TRIGGER (Blue+Left)"),
                ReactionLightInputNeed.Trigger, left: true, triggerFamily: true),
            // Blue+Right → Grip
            Flash(ReactionLightGuidedDialogue.YourTurnMapped("GRIP (Blue+Right)"),
                ReactionLightInputNeed.Grip, right: true, triggerFamily: true),
            // Green+Left → Grip
            Flash(ReactionLightGuidedDialogue.YourTurnMapped("GRIP (Green+Left)"),
                ReactionLightInputNeed.Grip, left: true, triggerFamily: false),
            // Green+Right → Trigger
            Flash(ReactionLightGuidedDialogue.YourTurnMapped("TRIGGER (Green+Right)"),
                ReactionLightInputNeed.Trigger, right: true, triggerFamily: false),
            Talk(ReactionLightGuidedDialogue.Completion(4))
        };
    }

    static ReactionLightGuidedBeat Talk(string line, float waitAfter = 0.4f)
    {
        return new ReactionLightGuidedBeat
        {
            kind = ReactionLightGuidedBeatKind.Talk,
            line = line,
            waitAfter = waitAfter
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
            waitAfter = 0.45f
        };
    }
}
