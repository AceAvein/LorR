using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bible-aligned Object Placement phase table (same scene, dynamic rules).
/// Phase I: 3×10 fruits/veg, no timer.
/// Phase II–IV: 1×10 with escalating categories, time gates, advanced inputs.
/// </summary>
public enum ObjectPlacementInputMode
{
    GripOnly = 0,
    TriggerOnly = 1,
    GripAndTrigger = 2,
    Grip = 3,
    TimedGrip = 4,
    JoystickAndGrip = 5,
    Trigger = 6,
    TimedTrigger = 7
}

public struct ObjectPlacementPhaseSettings
{
    public int phase;
    public int setCount;
    public int itemsPerSet;
    public bool timeLimited;
    public float timeLimitSec;
    public bool swapBoxesEveryFive;
    public bool requireBoxDelivery;
    public ObjectPlacementGroceryKind[] kinds;
}

public static class ObjectPlacementPhaseConfig
{
    public static int ActivePhase =>
        ProgressionConfig.ClampPhase(ProgressionSessionContext.SelectedPhase);

    public static string PhaseLabel(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2: return "Phase II";
            case 3: return "Phase III";
            case 4: return "Phase IV";
            default: return "Phase I";
        }
    }

    public static ObjectPlacementPhaseSettings Get(int phase)
    {
        phase = ProgressionConfig.ClampPhase(phase);
        switch (phase)
        {
            case 2:
                return new ObjectPlacementPhaseSettings
                {
                    phase = 2,
                    setCount = 1,
                    itemsPerSet = 10,
                    timeLimited = true,
                    timeLimitSec = 30f,
                    swapBoxesEveryFive = false,
                    requireBoxDelivery = true,
                    kinds = new[]
                    {
                        ObjectPlacementGroceryKind.Fruit,
                        ObjectPlacementGroceryKind.Vegetable,
                        ObjectPlacementGroceryKind.Beverage
                    }
                };
            case 3:
                return new ObjectPlacementPhaseSettings
                {
                    phase = 3,
                    setCount = 1,
                    itemsPerSet = 10,
                    timeLimited = true,
                    timeLimitSec = 25f,
                    swapBoxesEveryFive = false,
                    requireBoxDelivery = true,
                    kinds = new[]
                    {
                        ObjectPlacementGroceryKind.Fruit,
                        ObjectPlacementGroceryKind.Vegetable,
                        ObjectPlacementGroceryKind.Beverage,
                        ObjectPlacementGroceryKind.Fragile
                    }
                };
            case 4:
                return new ObjectPlacementPhaseSettings
                {
                    phase = 4,
                    setCount = 1,
                    itemsPerSet = 10,
                    timeLimited = true,
                    timeLimitSec = 20f,
                    swapBoxesEveryFive = true,
                    requireBoxDelivery = true,
                    kinds = new[]
                    {
                        ObjectPlacementGroceryKind.Fruit,
                        ObjectPlacementGroceryKind.Vegetable,
                        ObjectPlacementGroceryKind.Beverage,
                        ObjectPlacementGroceryKind.Fragile,
                        ObjectPlacementGroceryKind.Gadget
                    }
                };
            default:
                return new ObjectPlacementPhaseSettings
                {
                    phase = 1,
                    setCount = ObjectPlacementGroceryCatalog.PhaseISetCount,
                    itemsPerSet = ObjectPlacementGroceryCatalog.PhaseIItemsPerSet,
                    timeLimited = false,
                    timeLimitSec = 0f,
                    swapBoxesEveryFive = false,
                    requireBoxDelivery = true,
                    kinds = new[]
                    {
                        ObjectPlacementGroceryKind.Fruit,
                        ObjectPlacementGroceryKind.Vegetable
                    }
                };
        }
    }

    public static ObjectPlacementInputMode ResolveInputMode(int phase, ObjectPlacementGroceryKind kind)
    {
        phase = ProgressionConfig.ClampPhase(phase);
        switch (kind)
        {
            case ObjectPlacementGroceryKind.Fruit:
                return ObjectPlacementInputMode.GripOnly;
            case ObjectPlacementGroceryKind.Vegetable:
                return ObjectPlacementInputMode.TriggerOnly;
            case ObjectPlacementGroceryKind.Beverage:
                return ObjectPlacementInputMode.GripAndTrigger;
            case ObjectPlacementGroceryKind.Fragile:
                // Phase III: joystick / timed grip / grip (random).
                if (phase >= 3)
                {
                    int roll = Random.Range(0, 3);
                    if (roll == 0) return ObjectPlacementInputMode.JoystickAndGrip;
                    if (roll == 1) return ObjectPlacementInputMode.TimedGrip;
                    return ObjectPlacementInputMode.Grip;
                }
                return ObjectPlacementInputMode.Grip;
            case ObjectPlacementGroceryKind.Gadget:
                // Phase IV: timed trigger / trigger (random).
                if (phase >= 4)
                    return Random.Range(0, 2) == 0
                        ? ObjectPlacementInputMode.TimedTrigger
                        : ObjectPlacementInputMode.Trigger;
                return ObjectPlacementInputMode.Trigger;
            default:
                return ObjectPlacementInputMode.GripOnly;
        }
    }

    public static bool RequiresApproachFromBelow(ObjectPlacementGroceryKind kind)
    {
        return kind == ObjectPlacementGroceryKind.Fragile;
    }

    public static ObjectPlacementSortBox.BoxId BoxForKind(ObjectPlacementGroceryKind kind)
    {
        switch (kind)
        {
            case ObjectPlacementGroceryKind.Fruit: return ObjectPlacementSortBox.BoxId.Yellow;
            case ObjectPlacementGroceryKind.Vegetable: return ObjectPlacementSortBox.BoxId.Red;
            case ObjectPlacementGroceryKind.Beverage: return ObjectPlacementSortBox.BoxId.Blue;
            case ObjectPlacementGroceryKind.Fragile: return ObjectPlacementSortBox.BoxId.Green;
            case ObjectPlacementGroceryKind.Gadget: return ObjectPlacementSortBox.BoxId.Brown;
            default: return ObjectPlacementSortBox.BoxId.Yellow;
        }
    }

    public static string InputHint(ObjectPlacementInputMode mode)
    {
        switch (mode)
        {
            case ObjectPlacementInputMode.GripOnly:
            case ObjectPlacementInputMode.Grip:
                return "GRIP";
            case ObjectPlacementInputMode.TriggerOnly:
            case ObjectPlacementInputMode.Trigger:
                return "TRIGGER";
            case ObjectPlacementInputMode.GripAndTrigger:
                return "GRIP + TRIGGER";
            case ObjectPlacementInputMode.TimedGrip:
                return "QUICK GRIP";
            case ObjectPlacementInputMode.TimedTrigger:
                return "QUICK TRIGGER";
            case ObjectPlacementInputMode.JoystickAndGrip:
                return "JOYSTICK + GRIP";
            default:
                return "PICK UP";
        }
    }

    public static void BuildBalancedBatch(
        ObjectPlacementPhaseSettings settings,
        System.Func<ObjectPlacementGroceryKind, GameObject> takeTemplate,
        List<(GameObject template, ObjectPlacementGroceryKind kind)> into)
    {
        into.Clear();
        if (settings.kinds == null || settings.kinds.Length == 0 || takeTemplate == null)
            return;

        int n = Mathf.Max(1, settings.itemsPerSet);
        int kinds = settings.kinds.Length;
        int baseCount = n / kinds;
        int rem = n % kinds;

        for (int k = 0; k < kinds; k++)
        {
            int count = baseCount + (k < rem ? 1 : 0);
            ObjectPlacementGroceryKind kind = settings.kinds[k];
            for (int i = 0; i < count; i++)
            {
                GameObject template = takeTemplate(kind);
                if (template != null)
                    into.Add((template, kind));
            }
        }
    }
}
