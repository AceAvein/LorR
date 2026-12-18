/// <summary>
/// Super-Guided Object Placement beats.
/// Phase I: welcome → gestures → Start → visual demo (sort + box delivery) →
/// yellow + red place → player box delivery → Results.
/// Guided never starts Simulation practice.
/// </summary>
public enum ObjectPlacementGuidedBeatKind
{
    Talk = 0,
    TalkAndWait = 1,
    PlayerPlace = 2,
    EnsureConveyor = 3, // legacy Phase II–IV
    WaitGesture = 4,
    WaitStartButton = 5,
    HandDemo = 6,
    PlayerBoxDelivery = 7
}

public struct ObjectPlacementGuidedBeat
{
    public ObjectPlacementGuidedBeatKind kind;
    public string line;
    public ObjectPlacementGroceryKind placeKind;
    public ReactionLightInputNeed gestureNeed;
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

    /// <summary>Phase I Super Guided — Start button gated; Results only (no practice).</summary>
    static ObjectPlacementGuidedBeat[] Phase1()
    {
        return new[]
        {
            Talk(ObjectPlacementGuidedDialogue.Welcome(1)),
            Talk(ObjectPlacementGuidedDialogue.TeachControls),
            Talk(ObjectPlacementGuidedDialogue.TryGestureGripNow),
            Gesture(ObjectPlacementGuidedDialogue.GestureHoldGrip, ReactionLightInputNeed.Grip),
            Talk(ObjectPlacementGuidedDialogue.TryGestureTriggerNow),
            Gesture(ObjectPlacementGuidedDialogue.GestureHoldTrigger, ReactionLightInputNeed.Trigger),
            Talk(ObjectPlacementGuidedDialogue.TeachStartButton),
            Talk(ObjectPlacementGuidedDialogue.PressStartNow),
            WaitStart(),
            HandDemo(),
            Place(ObjectPlacementGroceryKind.Fruit, ObjectPlacementGuidedDialogue.YourTurnYellow),
            Place(ObjectPlacementGroceryKind.Vegetable, ObjectPlacementGuidedDialogue.YourTurnRed),
            Talk(ObjectPlacementGuidedDialogue.YourTurnBoxes),
            BoxDelivery(),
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

    static ObjectPlacementGuidedBeat Talk(string line, float waitAfter = 0.35f)
    {
        return new ObjectPlacementGuidedBeat
        {
            kind = ObjectPlacementGuidedBeatKind.Talk,
            line = line,
            waitAfter = waitAfter
        };
    }

    static ObjectPlacementGuidedBeat Gesture(string line, ReactionLightInputNeed need)
    {
        return new ObjectPlacementGuidedBeat
        {
            kind = ObjectPlacementGuidedBeatKind.WaitGesture,
            line = line,
            gestureNeed = need,
            waitAfter = 0.3f
        };
    }

    static ObjectPlacementGuidedBeat WaitStart()
    {
        return new ObjectPlacementGuidedBeat
        {
            kind = ObjectPlacementGuidedBeatKind.WaitStartButton,
            waitAfter = 0.25f
        };
    }

    static ObjectPlacementGuidedBeat HandDemo()
    {
        return new ObjectPlacementGuidedBeat
        {
            kind = ObjectPlacementGuidedBeatKind.HandDemo,
            waitAfter = 0.3f
        };
    }

    static ObjectPlacementGuidedBeat BoxDelivery()
    {
        return new ObjectPlacementGuidedBeat
        {
            kind = ObjectPlacementGuidedBeatKind.PlayerBoxDelivery,
            waitAfter = 0.35f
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
            waitAfter = 0.4f
        };
    }
}
