/// <summary>Canon Reaction Light Guided lines (Flow + Dialogue).</summary>
public static class ReactionLightGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Phase II Reaction Light. Two colors: Green needs Grip, Blue needs Trigger. Match the color, then poke.";
            case 3:
                return "Phase III Reaction Light. Flashes are faster. Each may require Trigger or Grip. Identify the target, then use the assigned input.";
            case 4:
                return "Phase IV Reaction Light. Green or Blue plus left/right position choose Trigger or Grip. Red stays idle — do not use it as a cue.";
            default:
                return "Phase I Reaction Light. Welcome! Lights appear on the board. Identify the active target and respond with your non-dominant controller.";
        }
    }

    public static string NonDominant =>
        "Before we begin, use your highlighted non-dominant-hand controller.";

    public static string DemoBasic =>
        "Watch carefully. When a light becomes active, quickly identify its location and respond. One light flashes about every three seconds.";

    public static string YourTurnBasic =>
        "Now it's your turn! When you see an active light, poke it while holding Grip or Trigger.";

    public static string DemoTwoColor =>
        "Each active target may require a different controller input. Green = Grip. Blue = Trigger.";

    public static string YourTurnTrigger =>
        "Your turn! This is a Blue target — poke it while holding Trigger.";

    public static string YourTurnGrip =>
        "Your turn! This is a Green target — poke it while holding Grip.";

    public static string DemoMulti =>
        "Lights will appear about every 0.8 seconds. Identify the active target first, then use the correct Trigger or Grip.";

    public static string DemoColorPosition =>
        "Color plus position decide the input: Blue+Left=Trigger, Blue+Right=Grip, Green+Left=Grip, Green+Right=Trigger. Red is idle only.";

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
                return "Guidance: Green = Grip, Blue = Trigger — match the color before you poke.";
            case 3:
                return "Guidance: Faster flashes — decide Trigger/Grip as soon as the light appears.";
            case 4:
                return "Guidance: Blue/Green + left/right decide Trigger vs Grip. Ignore red idle lights.";
            default:
                return "Guidance: Watch the board, poke the active light with Grip or Trigger.";
        }
    }
}
