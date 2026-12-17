/// <summary>
/// Flow + Dialogue Object Placement Guided beats.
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
            Talk(ObjectPlacementGuidedDialogue.ControlsOverview),
            EnsureConveyor("Press Start so the items can move."),
            Place(ObjectPlacementGroceryKind.Fruit, ObjectPlacementGuidedDialogue.YellowPractice),
            Place(ObjectPlacementGroceryKind.Vegetable, ObjectPlacementGuidedDialogue.RedPractice),
            Talk(ObjectPlacementGuidedDialogue.Completion(1))
        };
    }

    static ObjectPlacementGuidedBeat[] Phase2()
    {
        return new[]
        {
            Talk(ObjectPlacementGuidedDialogue.Welcome(2)),
            Talk(ObjectPlacementGuidedDialogue.BlueDemo),
            EnsureConveyor("Press Start so the items can move."),
            Place(ObjectPlacementGroceryKind.Beverage, ObjectPlacementGuidedDialogue.BlueDemo),
            Talk(ObjectPlacementGuidedDialogue.Completion(2))
        };
    }

    static ObjectPlacementGuidedBeat[] Phase3()
    {
        return new[]
        {
            Talk(ObjectPlacementGuidedDialogue.Welcome(3)),
            Talk(ObjectPlacementGuidedDialogue.GreenDemo),
            Talk(ObjectPlacementGuidedDialogue.TimedHint),
            EnsureConveyor("Press Start so the items can move."),
            Place(ObjectPlacementGroceryKind.Fragile, ObjectPlacementGuidedDialogue.GreenDemo),
            Talk(ObjectPlacementGuidedDialogue.Completion(3))
        };
    }

    static ObjectPlacementGuidedBeat[] Phase4()
    {
        return new[]
        {
            Talk(ObjectPlacementGuidedDialogue.Welcome(4)),
            Talk(ObjectPlacementGuidedDialogue.Phase4Demo),
            Talk(ObjectPlacementGuidedDialogue.BoxesMoved),
            EnsureConveyor("Press Start so the items can move."),
            Place(ObjectPlacementGroceryKind.Fruit, ObjectPlacementGuidedDialogue.Phase4Demo),
            Place(ObjectPlacementGroceryKind.Vegetable, ObjectPlacementGuidedDialogue.Phase4Demo),
            Place(ObjectPlacementGroceryKind.Beverage, ObjectPlacementGuidedDialogue.Phase4Demo),
            Place(ObjectPlacementGroceryKind.Fragile, ObjectPlacementGuidedDialogue.Phase4Demo),
            Place(ObjectPlacementGroceryKind.Gadget, ObjectPlacementGuidedDialogue.Phase4Demo),
            Talk(ObjectPlacementGuidedDialogue.Completion(4))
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
