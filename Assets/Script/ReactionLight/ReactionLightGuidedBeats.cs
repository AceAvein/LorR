/// <summary>
/// Flow + Dialogue Reaction Light Guided beats.
/// Phase IV practice uses bible color+position mapping plus Flow distraction lights.
/// </summary>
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
            Talk(ReactionLightGuidedDialogue.Phase1IntroPractice),
            Flash(ReactionLightGuidedDialogue.YourTurnBasic, ReactionLightInputNeed.Any),
            Talk(ReactionLightGuidedDialogue.Completion(1))
        };
    }

    static ReactionLightGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(2)),
            Talk(ReactionLightGuidedDialogue.DemoTwoColor),
            Flash(ReactionLightGuidedDialogue.Phase2Practice, ReactionLightInputNeed.Grip),
            Flash(ReactionLightGuidedDialogue.Phase2Practice, ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.Completion(2))
        };
    }

    static ReactionLightGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(3)),
            Talk(ReactionLightGuidedDialogue.DemoMulti),
            Flash(ReactionLightGuidedDialogue.Phase3Practice, ReactionLightInputNeed.Grip),
            Flash(ReactionLightGuidedDialogue.Phase3Practice, ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.Completion(3))
        };
    }

    static ReactionLightGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(4)),
            Talk(ReactionLightGuidedDialogue.DemoColorPosition),
            Flash(ReactionLightGuidedDialogue.Phase4Practice, ReactionLightInputNeed.Trigger, left: true, triggerFamily: true),
            Flash(ReactionLightGuidedDialogue.Phase4Practice, ReactionLightInputNeed.Grip, right: true, triggerFamily: true),
            Flash(ReactionLightGuidedDialogue.Phase4Practice, ReactionLightInputNeed.Grip, left: true, triggerFamily: false),
            Flash(ReactionLightGuidedDialogue.Phase4Practice, ReactionLightInputNeed.Trigger, right: true, triggerFamily: false),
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
