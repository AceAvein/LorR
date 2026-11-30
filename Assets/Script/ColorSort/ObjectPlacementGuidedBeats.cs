/// <summary>
/// Step-by-step Guided beat scripts for Object Placement (Flow + Dialogue).
/// Teaching beats run before the free practice set for that phase.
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
            Talk("Welcome to the Object Placement station! You will pick up grocery items and place them into the matching colored boxes."),
            Talk("Before we begin, use your non-dominant-hand controller for the entire activity."),
            Talk("Grip is your middle finger. Trigger is your index finger. Items may need Grip, Trigger, or both."),
            EnsureConveyor("Press the green Start button on the station so the conveyor begins moving."),
            Talk("Watch first: yellow fruits use Grip only, then go into the yellow box."),
            Place(ObjectPlacementGroceryKind.Fruit,
                "Now it's your turn! Press and hold Grip to pick up the yellow item. Place it in the yellow box, then release Grip."),
            Talk("Great! Next: red vegetables use Trigger only, then go into the red box."),
            Place(ObjectPlacementGroceryKind.Vegetable,
                "Use Trigger to pick up the red item. Place it inside the red box and release."),
            Talk("Excellent. Next you will practice a full Phase I set — yellow and red only, with no time pressure. I will correct you if needed.")
        };
    }

    static ObjectPlacementGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk("Guided Phase II. You already know yellow Grip and red Trigger. Now we add blue beverages."),
            Talk("Blue beverages require Grip and Trigger together, then go into the blue box."),
            EnsureConveyor("Press the green Start button on the station so the conveyor begins moving."),
            Talk("Watch the idea: hold Grip and Trigger at the same time before you move the blue item."),
            Place(ObjectPlacementGroceryKind.Beverage,
                "Your turn! Press Grip and Trigger together, pick up the blue item, and place it in the blue box."),
            Talk("Good. Next is a timed Phase II practice set — fruits, vegetables, and beverages under 30 seconds.")
        };
    }

    static ObjectPlacementGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk("Guided Phase III. Fragile green items need a special approach and may use Grip, timed Grip, or Joystick+Grip."),
            Talk("Approach fragile items from below. Move your controller underneath before grabbing."),
            EnsureConveyor("Press the green Start button on the station so the conveyor begins moving."),
            Talk("Watch the cue on the screen. Complete the required input within about two seconds when timed."),
            Place(ObjectPlacementGroceryKind.Fragile,
                "Your turn! Approach from below, follow the screen instruction, and place the item in the green box."),
            Talk("Well done. Next is a timed Phase III practice set under 25 seconds, including fragile items.")
        };
    }

    static ObjectPlacementGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk("Guided Phase IV — advanced sorting. You will handle all five categories, including gadgets."),
            Talk("Gadgets use Trigger or timed Trigger. After every five items, the boxes may change positions."),
            EnsureConveyor("Press the green Start button on the station so the conveyor begins moving."),
            Talk("If boxes move, pause, find the correct color again, then continue."),
            Place(ObjectPlacementGroceryKind.Gadget,
                "Your turn! Follow the screen input for this gadget and place it in the brown box."),
            Talk("Excellent. Next is a timed Phase IV practice set under 20 seconds. Stay alert for box swaps.")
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
