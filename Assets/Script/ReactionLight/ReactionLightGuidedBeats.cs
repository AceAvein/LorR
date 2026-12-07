/// <summary>
/// Uniform Guided format: spoon-feed → short test → practice set.
/// Phase I = basics. Phase II–IV = NEW skill only.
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
            Talk(ReactionLightGuidedDialogue.SpoonFeedIntro),
            Talk(ReactionLightGuidedDialogue.DemoBasic),
            Talk("Spoon-feed: when a light turns active — 1) see it, 2) hold Grip or Trigger, 3) poke the light."),
            Flash("Do it with me: poke the active light while holding Grip or Trigger.", ReactionLightInputNeed.Any),
            Talk(ReactionLightGuidedDialogue.TestIntro),
            Flash("Test: poke the active light (Grip or Trigger).", ReactionLightInputNeed.Any),
            Talk(ReactionLightGuidedDialogue.PracticeHandoff(1))
        };
    }

    static ReactionLightGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(2)),
            Talk(ReactionLightGuidedDialogue.SpoonFeedIntro),
            Talk(ReactionLightGuidedDialogue.DemoTwoColor),
            Talk("Spoon-feed Green: 1) See GREEN. 2) Hold GRIP. 3) Poke the green light."),
            Flash("Do it with me: GREEN → hold GRIP → poke.", ReactionLightInputNeed.Grip),
            Talk("Spoon-feed Blue: 1) See BLUE. 2) Hold TRIGGER. 3) Poke the blue light."),
            Flash("Do it with me: BLUE → hold TRIGGER → poke.", ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.TestIntro),
            Flash("Test: GREEN → GRIP → poke.", ReactionLightInputNeed.Grip),
            Flash("Test: BLUE → TRIGGER → poke.", ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.PracticeHandoff(2))
        };
    }

    static ReactionLightGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(3)),
            Talk(ReactionLightGuidedDialogue.SpoonFeedIntro),
            Talk(ReactionLightGuidedDialogue.DemoMulti),
            Talk("Spoon-feed: same Green=Grip / Blue=Trigger — but decide immediately when it flashes."),
            Flash("Do it with me (fast): GREEN → GRIP → poke.", ReactionLightInputNeed.Grip),
            Flash("Do it with me (fast): BLUE → TRIGGER → poke.", ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.TestIntro),
            Flash("Test (fast): GREEN → GRIP.", ReactionLightInputNeed.Grip),
            Flash("Test (fast): BLUE → TRIGGER.", ReactionLightInputNeed.Trigger),
            Talk(ReactionLightGuidedDialogue.PracticeHandoff(3))
        };
    }

    static ReactionLightGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(ReactionLightGuidedDialogue.Welcome(4)),
            Talk(ReactionLightGuidedDialogue.SpoonFeedIntro),
            Talk(ReactionLightGuidedDialogue.DemoColorPosition),
            Talk("Spoon-feed Blue+Left: hold TRIGGER, poke left blue."),
            Flash(ReactionLightGuidedDialogue.YourTurnMapped("TRIGGER (Blue+Left)"),
                ReactionLightInputNeed.Trigger, left: true, triggerFamily: true),
            Talk("Spoon-feed Blue+Right: hold GRIP, poke right blue."),
            Flash(ReactionLightGuidedDialogue.YourTurnMapped("GRIP (Blue+Right)"),
                ReactionLightInputNeed.Grip, right: true, triggerFamily: true),
            Talk("Spoon-feed Green+Left: hold GRIP, poke left green."),
            Flash(ReactionLightGuidedDialogue.YourTurnMapped("GRIP (Green+Left)"),
                ReactionLightInputNeed.Grip, left: true, triggerFamily: false),
            Talk("Spoon-feed Green+Right: hold TRIGGER, poke right green."),
            Flash(ReactionLightGuidedDialogue.YourTurnMapped("TRIGGER (Green+Right)"),
                ReactionLightInputNeed.Trigger, right: true, triggerFamily: false),
            Talk(ReactionLightGuidedDialogue.TestIntro),
            Flash("Test: Blue+Left → TRIGGER.", ReactionLightInputNeed.Trigger, left: true, triggerFamily: true),
            Flash("Test: Green+Right → TRIGGER.", ReactionLightInputNeed.Trigger, right: true, triggerFamily: false),
            Talk(ReactionLightGuidedDialogue.PracticeHandoff(4))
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
