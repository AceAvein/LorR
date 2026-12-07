/// <summary>
/// Uniform Guided format (all modules):
/// 1) Spoon-feed — tiny steps + coached try
/// 2) Test — same skill, shorter prompt
/// 3) Full practice set (lesson handoff)
/// Phase I = full basics. Phase II–IV = NEW skill only.
/// </summary>
public enum ObjectPlacementGuidedBeatKind
{
    Talk = 0,
    TalkAndWait = 1,
    PlayerPlace = 2,
    EnsureConveyor = 3
}

public struct ObjectPlacementGuidedBeat
{
    public ObjectPlacementGuidedBeatKind kind;
    public string line;
    public ObjectPlacementGroceryKind placeKind;
    public float waitAfter;
}

public static class ObjectPlacementGuidedBeats
{
    public static ObjectPlacementGuidedBeat[] ForPhase(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2: return Phase2();
            case 3: return Phase3();
            case 4: return Phase4();
            default: return Phase1();
        }
    }

    static ObjectPlacementGuidedBeat[] Phase1()
    {
        return new[]
        {
            Talk(ObjectPlacementGuidedDialogue.Welcome(1)),
            Talk(ObjectPlacementGuidedDialogue.NonDominantReminder),
            Talk(ObjectPlacementGuidedDialogue.SpoonFeedIntro),
            Talk(ObjectPlacementGuidedDialogue.ControlsOverview),
            EnsureConveyor("Step 1: press the green Start button so the conveyor moves."),
            Talk("Spoon-feed — Yellow fruit: 1) Hold Grip. 2) Pick up the yellow item. 3) Put it in the yellow box. 4) Release Grip."),
            Place(ObjectPlacementGroceryKind.Fruit,
                "Do it with me: Grip → yellow item → yellow box → release."),
            Talk("Spoon-feed — Red vegetable: 1) Hold Trigger. 2) Pick up the red item. 3) Put it in the red box. 4) Release Trigger."),
            Place(ObjectPlacementGroceryKind.Vegetable,
                "Do it with me: Trigger → red item → red box → release."),
            Talk(ObjectPlacementGuidedDialogue.TestIntro),
            Place(ObjectPlacementGroceryKind.Fruit, "Test: yellow fruit → yellow box (Grip)."),
            Place(ObjectPlacementGroceryKind.Vegetable, "Test: red vegetable → red box (Trigger)."),
            Talk(ObjectPlacementGuidedDialogue.PracticeHandoff(1))
        };
    }

    static ObjectPlacementGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(ObjectPlacementGuidedDialogue.Welcome(2)),
            Talk(ObjectPlacementGuidedDialogue.SpoonFeedIntro),
            Talk("NEW: blue beverages. Yellow/Red stay in play later — this lesson is Blue only."),
            Talk("Blue steps: 1) Press Grip AND Trigger together. 2) Pick up the blue item. 3) Place in the blue box. 4) Release both."),
            EnsureConveyor("Press the green Start button so the conveyor moves."),
            Place(ObjectPlacementGroceryKind.Beverage,
                "Do it with me: Grip+Trigger → blue item → blue box → release."),
            Talk(ObjectPlacementGuidedDialogue.TestIntro),
            Place(ObjectPlacementGroceryKind.Beverage, "Test: blue beverage → blue box (Grip+Trigger)."),
            Talk(ObjectPlacementGuidedDialogue.PracticeHandoff(2))
        };
    }

    static ObjectPlacementGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(ObjectPlacementGuidedDialogue.Welcome(3)),
            Talk(ObjectPlacementGuidedDialogue.SpoonFeedIntro),
            Talk("NEW: green fragile. Earlier colors stay in play later — this lesson is Green only."),
            Talk("Fragile steps: 1) Move under the item. 2) Follow the screen input (Grip / timed Grip / Joystick+Grip). 3) Place in the green box."),
            EnsureConveyor("Press the green Start button so the conveyor moves."),
            Place(ObjectPlacementGroceryKind.Fragile,
                "Do it with me: approach from below → follow the screen → green box."),
            Talk(ObjectPlacementGuidedDialogue.TestIntro),
            Place(ObjectPlacementGroceryKind.Fragile, "Test: fragile → from below → green box."),
            Talk(ObjectPlacementGuidedDialogue.PracticeHandoff(3))
        };
    }

    static ObjectPlacementGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(ObjectPlacementGuidedDialogue.Welcome(4)),
            Talk(ObjectPlacementGuidedDialogue.SpoonFeedIntro),
            Talk("NEW: brown gadgets + box swaps every 5 items. Other colors stay in play later — this lesson is Brown only."),
            Talk("Gadget steps: 1) Read the screen (Trigger or timed Trigger). 2) Pick up the gadget. 3) Find the brown box (even if it moved). 4) Place and release."),
            EnsureConveyor("Press the green Start button so the conveyor moves."),
            Place(ObjectPlacementGroceryKind.Gadget,
                "Do it with me: follow the screen → brown box."),
            Talk(ObjectPlacementGuidedDialogue.TestIntro),
            Place(ObjectPlacementGroceryKind.Gadget, "Test: gadget → brown box (Trigger / timed Trigger)."),
            Talk(ObjectPlacementGuidedDialogue.PracticeHandoff(4))
        };
    }

    static ObjectPlacementGuidedBeat Talk(string line, float waitAfter = 0.45f)
    {
        return new ObjectPlacementGuidedBeat
        {
            kind = ObjectPlacementGuidedBeatKind.Talk,
            line = line,
            waitAfter = waitAfter
        };
    }

    static ObjectPlacementGuidedBeat EnsureConveyor(string line)
    {
        return new ObjectPlacementGuidedBeat
        {
            kind = ObjectPlacementGuidedBeatKind.EnsureConveyor,
            line = line,
            waitAfter = 0.35f
        };
    }

    static ObjectPlacementGuidedBeat Place(ObjectPlacementGroceryKind kind, string line)
    {
        return new ObjectPlacementGuidedBeat
        {
            kind = ObjectPlacementGuidedBeatKind.PlayerPlace,
            line = line,
            placeKind = kind,
            waitAfter = 0.55f
        };
    }
}
