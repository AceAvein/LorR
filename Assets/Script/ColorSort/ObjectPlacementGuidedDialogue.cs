/// <summary>Object Placement Guided Dr. lines. Phase I Super Guided + legacy Phase II–IV lines.</summary>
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
                return "Welcome to the Object Placement station. I will teach you how to sort grocery items into the correct colored boxes with your non-dominant hand. Take your time — this is a tutorial, not the full simulation.";
        }
    }

    public static string TeachControls =>
        "Grip uses your middle finger. Trigger uses your index finger. Yellow fruit items need Grip. Red vegetable items need Trigger. Place each item in the matching box, then release.";

    public static string TryGestureGripNow =>
        "First, practice Grip on your non-dominant controller. Squeeze and hold Grip. We will not continue until you complete this gesture.";

    public static string GestureHoldGrip =>
        "Squeeze and hold Grip now.";

    public static string TryGestureTriggerNow =>
        "Good. Now practice Trigger. Squeeze and hold Trigger on your non-dominant controller.";

    public static string GestureHoldTrigger =>
        "Squeeze and hold Trigger now.";

    public static string GestureNote(ReactionLightInputNeed need)
    {
        switch (need)
        {
            case ReactionLightInputNeed.Trigger:
                return "HOLD\nTRIGGER";
            case ReactionLightInputNeed.Grip:
                return "HOLD\nGRIP";
            default:
                return "HOLD";
        }
    }

    public static string TeachStartButton =>
        "Good. Next, poke the green Start button. A Press Here note will mark it.";

    public static string PressStartNow =>
        "Now poke the Start button to continue.";

    public static string HandDemoWatch =>
        "Watch this demonstration. Yellow fruits go to the yellow box with Grip. Red vegetables go to the red box with Trigger. After sorting, both boxes ride the left conveyor.";

    public static string HandDemoYellow =>
        "Yellow item — hold Grip, place it in the yellow box, then release Grip.";

    public static string HandDemoRed =>
        "Red item — hold Trigger, place it in the red box, then release Trigger.";

    public static string HandDemoBoxes =>
        "After the items are sorted, pick up each box with both hands and place it on the left conveyor so it rides out.";

    public static string HandDemoDone =>
        "That was the demonstration. Next you will try it yourself.";

    public static string YourTurnYellow =>
        "Your turn. Sort a yellow fruit with Grip into the yellow box. We stay on this step until you succeed.";

    public static string YourTurnRed =>
        "Now sort a red vegetable with Trigger into the red box. We stay on this step until you succeed.";

    public static string YourTurnBoxes =>
        "Last step. Use both hands to place the yellow box and the red box on the left conveyor. We stay here until both boxes ride out.";

    public static string PlaceHerePrompt =>
        "Use the correct input and place it in the matching box.";

    public static string NicePlace =>
        "Nice placement. Keep going.";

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
        "Well done! You have completed the guided Object Placement activity. You can proceed to the Simulation when you are ready.";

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
