/// <summary>
/// Canon Object Placement Guided lines (Flow + Dialogue).
/// Phase-scoped so Guided difficulty matches Unguided Phase I–IV.
/// </summary>
public static class ObjectPlacementGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Phase II Object Placement. Fruits, vegetables, and beverages — Grip, Trigger, or both as shown.";
            case 3:
                return "Phase III Object Placement. Fragile items need approach-from-below and special inputs. Watch the screen.";
            case 4:
                return "Phase IV Object Placement. All categories — boxes may move. Check category and input every time.";
            default:
                return "Phase I Object Placement. Welcome! Pick up groceries with the correct Grip/Trigger input and place them in the matching colored boxes.";
        }
    }

    public static string NonDominantReminder =>
        "Use your non-dominant-hand controller for the entire activity.";

    public static string ControlsOverview =>
        "Grip = middle finger. Trigger = index finger. Some items need Grip, Trigger, or both together.";

    public static string PracticePrompt(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Yellow = Grip → yellow box. Red = Trigger → red box. Blue = Grip+Trigger → blue box.";
            case 3:
                return "Fragile (green): approach from below, then follow the timed / joystick / grip cue.";
            case 4:
                return "Identify category + input, then place. After every 5 items, boxes may swap places.";
            default:
                return "Yellow fruit = Grip → yellow box. Red vegetable = Trigger → red box.";
        }
    }

    public static string WrongInput =>
        "That is not the correct button for this item. Check the instruction prompt and use the required controller input.";

    public static string WrongBox(string boxHint)
    {
        if (string.IsNullOrEmpty(boxHint))
            return "That's the wrong box! Check the item's category and move it to the correct location.";
        return "That's the wrong box! This item belongs in the " + boxHint + " box.";
    }

    public static string WrongApproach =>
        "Your controller is approaching the item from the wrong direction. Move underneath the object and try again.";

    public static string TooSlow =>
        "That took too long! Follow the displayed instruction and complete the required controller action within the time limit.";

    public static string BoxesMoved =>
        "Attention! The boxes have changed positions. Observe their new locations, then continue sorting.";

    public static string Completion(int phase)
    {
        return "Well done! You have completed the guided Phase " +
               ProgressionConfig.ClampPhase(phase) +
               " Object Placement activity. Let's review your performance.";
    }

    public static string GuidanceSummary(int phase, float accuracy, int incorrect)
    {
        if (incorrect <= 0 && accuracy >= 90f)
            return "Guidance: Strong control match — ready for Simulation when you are.";

        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Guidance: Recheck Grip vs Trigger vs Grip+Trigger before lifting each item.";
            case 3:
                return "Guidance: For green/fragile, approach from below and finish the timed cue quickly.";
            case 4:
                return "Guidance: After box swaps, pause, re-locate colors, then place carefully.";
            default:
                return "Guidance: Yellow→Grip, Red→Trigger. Focus on the matching box color.";
        }
    }

    public static string BoxColorName(ObjectPlacementSortBox.BoxId id)
    {
        switch (id)
        {
            case ObjectPlacementSortBox.BoxId.Yellow: return "yellow";
            case ObjectPlacementSortBox.BoxId.Red: return "red";
            case ObjectPlacementSortBox.BoxId.Blue: return "blue";
            case ObjectPlacementSortBox.BoxId.Green: return "green";
            case ObjectPlacementSortBox.BoxId.Brown: return "brown";
            default: return "correct";
        }
    }
}
