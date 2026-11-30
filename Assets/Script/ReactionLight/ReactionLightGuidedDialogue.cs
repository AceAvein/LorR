/// <summary>Canon Reaction Light Guided lines (Flow + Dialogue).</summary>
public static class ReactionLightGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Phase II Reaction Light. Two colors: one needs Trigger, the other needs Grip. Check the mapping before you respond.";
            case 3:
                return "Phase III is faster. Each flash may require Trigger or Grip. Identify the target, then use the assigned input.";
            case 4:
                return "Phase IV uses color and left/right position to choose Trigger or Grip. Read the mapping carefully.";
            default:
                return "Welcome to the Reaction Light station! Lights appear on the board. Identify the active target and respond with your non-dominant controller.";
        }
    }

    public static string NonDominant =>
        "Before we begin, use your highlighted non-dominant-hand controller.";

    public static string DemoBasic =>
        "Watch carefully. When a light becomes active, quickly identify its location and respond. One light flashes about every three seconds.";

    public static string YourTurnBasic =>
        "Now it's your turn! When you see an active light, poke it while holding Grip or Trigger.";

    public static string DemoTwoColor =>
        "Each active target may require a different controller input. Green family = Trigger. Blue family = Grip.";

    public static string YourTurnTrigger =>
        "Your turn! Respond to this Trigger target as quickly as you can.";

    public static string YourTurnGrip =>
        "Your turn! This target needs Grip. Press Grip while you poke it.";

    public static string DemoMulti =>
        "Lights will appear about every 0.8 seconds. Identify the active target first, then use the correct Trigger or Grip.";

    public static string DemoColorPosition =>
        "Color plus position decide the input: Red+Left=Trigger, Red+Right=Grip, Blue+Left=Grip, Blue+Right=Trigger.";

    public static string YourTurnMapped(string hint) =>
        "Your turn! This flash needs " + hint + ". Poke the lit target with that input.";

    public static string WrongInput =>
        "That was the wrong controller input. Review the response mapping and use the assigned button for the next target.";

    public static string Missed =>
        "You missed that target. Stay alert and prepare for the next active light.";

    public static string Completion(int phase) =>
        "Great job! You have completed the guided Phase " + ProgressionConfig.ClampPhase(phase) +
        " Reaction Light activity. Next is a full practice set — I will keep correcting you.";

    public static string GuidanceSummary(int phase, float accuracy)
    {
        if (accuracy >= 85f)
            return "Guidance: Strong reactions — ready for Simulation when you are.";
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Guidance: Recheck color → Trigger vs Grip before each poke.";
            case 3:
                return "Guidance: Faster flashes — decide Trigger/Grip as soon as the light appears.";
            case 4:
                return "Guidance: Use both color and left/right position to pick the input.";
            default:
                return "Guidance: Watch the board, poke the active light with Grip or Trigger.";
        }
    }
}
