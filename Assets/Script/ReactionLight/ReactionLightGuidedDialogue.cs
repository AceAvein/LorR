/// <summary>Canon Reaction Light Guided lines (Flow + Dialogue).</summary>
public static class ReactionLightGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Phase II Reaction Light. NEW: Green = Grip, Blue = Trigger. Match the color, then poke.";
            case 3:
                return "Phase III Reaction Light. NEW: faster flashes — same Green/Blue mapping, decide Trigger or Grip immediately.";
            case 4:
                return "Phase IV Reaction Light. NEW: color + left/right position choose Trigger or Grip. Red is idle only.";
            default:
                return "Phase I Reaction Light. Welcome! Lights appear on the board. Identify the active target and respond with your non-dominant controller.";
        }
    }

    public static string NonDominant =>
        "Before we begin, use your highlighted non-dominant-hand controller.";

    public static string SpoonFeedIntro =>
        "First I will spoon-feed you. Follow every step — I will tell you exactly which button and which light.";

    public static string TestIntro =>
        "Now a short test. Same skills — shorter coaching. Show me you remember.";

    public static string PracticeHandoff(int phase) =>
        "Great. Next is the full Phase " + ProgressionConfig.ClampPhase(phase) +
        " practice set. I will keep correcting you if needed.";

    public static string DemoBasic =>
        "When a light becomes active, identify it and respond. One light flashes about every three seconds.";

    public static string YourTurnBasic =>
        "Now it's your turn! When you see an active light, poke it while holding Grip or Trigger.";

    public static string DemoTwoColor =>
        "NEW rule: Green = Grip. Blue = Trigger. Red stays idle. Match the color before you poke.";

    public static string YourTurnTrigger =>
        "Your turn! Blue target — hold TRIGGER, then poke.";

    public static string YourTurnGrip =>
        "Your turn! Green target — hold GRIP, then poke.";

    public static string DemoMulti =>
        "NEW this phase: flashes are much faster (~0.8s). Green/Blue mapping is the same — identify, then input immediately.";

    public static string DemoColorPosition =>
        "NEW mapping: Blue+Left=Trigger, Blue+Right=Grip, Green+Left=Grip, Green+Right=Trigger. Red is idle only.";

    public static string YourTurnMapped(string hint) =>
        "Your turn! This flash needs " + hint + ". Poke the lit target with that input.";

    public static string WrongInput =>
        "That was the wrong controller input. Review the response mapping and use the assigned button for the next target.";

    public static string Missed =>
        "You missed that target. Stay alert and prepare for the next active light.";

    public static string Completion(int phase) => PracticeHandoff(phase);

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
