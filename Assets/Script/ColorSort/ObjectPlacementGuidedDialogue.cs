/// <summary>Canon Object Placement Guided lines (Flow + Dialogue, new section).</summary>
public static class ObjectPlacementGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "You're doing well! Now, let's make the activity a little more challenging. Some items will require you to use two controller inputs at the same time.";
            case 3:
                return "Now, let's try handling a more challenging item. Pay attention to the instruction displayed on the screen. Some items will require you to approach them from a specific direction before you can pick them up.";
            case 4:
                return "You have reached the advanced sorting exercise! You will now handle different types of grocery items in randomized order. Remember to check the category and controller instruction before picking up each item.";
            default:
                return "Welcome to the Object Placement station! In this activity, you will pick up different grocery items and place them into their corresponding colored boxes. You will need to identify each item's category, use the correct controller input, and carefully place it in the correct location.";
        }
    }

    public static string NonDominantReminder =>
        "Before starting, make sure you are using your non-dominant-hand controller. You will use this hand throughout the entire activity.";

    public static string ControlsOverview =>
        "Before we begin, let me explain the controller inputs. Grip is activated using your middle finger, while Trigger is activated using your index finger. Depending on the item, you may need to use Grip, Trigger, or both buttons simultaneously. Once you pick up an item, move it toward the corresponding colored box. Release the required button or buttons once the item is inside the box.";

    public static string YellowPractice =>
        "Let's begin with a yellow item. Press and hold Grip to pick it up. Now, move it toward the yellow box. Once the item is inside, release Grip.";

    public static string RedPractice =>
        "Great! Now, let's try a different control. This time, use Trigger to pick up the red item. Place it inside the red box and release the button.";

    public static string BlueDemo =>
        "This beverage item belongs in the blue box. Press Grip and Trigger together to pick it up. Move it carefully and release both controls once it is inside.";

    public static string GreenDemo =>
        "This item requires you to approach it from below. Move your controller underneath the object before attempting to pick it up. Once you have successfully grabbed it, place it inside the green box.";

    public static string TimedHint =>
        "Pay close attention to the instruction displayed on the screen. Complete the required controller action within the given time limit.";

    public static string Phase4Demo =>
        "Each item will appear in a different order. Identify its category, check the required controller input, and place it inside the corresponding box.";

    public static string Completion(int phase) =>
        "Well done! You have completed the guided Object Placement activity. Your placement accuracy, completion time, and handling errors have been recorded. Let's review your performance.";

    public static string PracticePrompt(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return BlueDemo;
            case 3:
                return GreenDemo;
            case 4:
                return Phase4Demo;
            default:
                return YellowPractice;
        }
    }

    public static string WrongInput =>
        "That is not the correct button for this item. Check the instruction prompt and use the required controller input.";

    public static string WrongTrigger =>
        "Remember to use Trigger for this item. Try pressing and holding the correct button before moving it.";

    public static string BothControls =>
        "Both controls are required for this item. Press Grip and Trigger at the same time before moving it.";

    public static string WrongBox(string boxHint)
    {
        if (string.IsNullOrEmpty(boxHint))
            return "That item was placed in the wrong box. Check its category and locate the correct box before trying again.";
        if (boxHint == "yellow")
            return "That's the wrong box! Look at the item's category again. This item belongs in the yellow box. Try moving it to the correct location.";
        if (boxHint == "blue")
            return "Check the item's category again. This item belongs in the blue box. Move it to the correct location.";
        return "That item was placed in the wrong box. Check its category and locate the correct box before trying again.";
    }

    public static string WrongApproach =>
        "Your controller is approaching the item from the wrong direction. Move underneath the object and try again.";

    public static string TooSlow =>
        "That took too long! Follow the displayed instruction and complete the required controller action within the time limit.";

    public static string Dropped =>
        "The item was dropped before reaching its destination. Pick it up again using the required control and carefully place it inside the correct box.";

    public static string BoxesMoved =>
        "Attention! The boxes have changed positions. Take a moment to observe their new locations. Continue sorting each item into its corresponding box.";

    public static string GuidanceSummary(int phase, float accuracy, int incorrect) =>
        GuidedFlowAssist.WithFinalLine(GuidedFlowAssist.GuidanceSummaryText());

    public static string SpoonFeedIntro => ControlsOverview;
    public static string TestIntro => YellowPractice;
    public static string PracticeHandoff(int phase) => Completion(phase);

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
