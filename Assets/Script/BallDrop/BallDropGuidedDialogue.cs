/// <summary>Canon Ball Drop Guided lines (Flow + Dialogue).</summary>
public static class BallDropGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Phase II Ball Drop. NEW: faster drops (~1.5 m/s). Same Grip catch — prepare earlier.";
            case 3:
                return "Phase III Ball Drop. NEW: ball-type rules — baseball = Trigger pinch, football = Grip+swing deflect.";
            case 4:
                return "Phase IV Ball Drop. NEW: higher speed with the same ball-type rules. Decide the action faster.";
            default:
                return "Phase I Ball Drop. Welcome! Balls will drop unpredictably. Catch them with your non-dominant hand using Grip.";
        }
    }

    public static string NonDominant =>
        "Before we begin, make sure you are using your highlighted non-dominant-hand controller.";

    public static string SpoonFeedIntro =>
        "First I will spoon-feed you. Follow every step — I will tell you exactly when to move and which button to press.";

    public static string TestIntro =>
        "Now a short test. Same skill — shorter coaching. Show me you remember.";

    public static string PracticeHandoff(int phase) =>
        "Great. Next is the full Phase " + ProgressionConfig.ClampPhase(phase) +
        " practice set. I will keep correcting you if needed.";

    public static string DemoGrip(float speed) =>
        "When the ball falls at about " + speed.ToString("0.0") +
        " meters per second, move into its path, then hold Grip to catch it.";

    public static string YourTurnGrip =>
        "Now it's your turn! Stay ready. Move your controller toward the ball and press and hold Grip to catch it.";

    public static string MissNoGrip =>
        "The ball was not caught. Press and hold Grip when your controller reaches the ball.";

    public static string MissTiming =>
        "The timing was off. Wait until the ball is close, then press Grip as it reaches your controller.";

    public static string DemoFaster =>
        "NEW this phase: balls fall faster. You already know Grip catch — focus on timing.";

    public static string DemoTypes =>
        "Watch carefully. For volleyballs and basketballs, catch with Grip. For baseballs, use Trigger pinch. For footballs, do not catch — press Grip and swing to deflect.";

    public static string DemoTypesNew =>
        "NEW rules: baseball → Trigger pinch. Football → Grip and swing to deflect (do not catch). Volleyball/basketball Grip catch stays the same.";

    public static string DemoFasterTypes =>
        "NEW this phase: same ball-type actions at higher speed. Recheck the ball, then Trigger pinch or deflect in time.";

    public static string YourTurnType(BallDropAction action)
    {
        switch (action)
        {
            case BallDropAction.CatchTrigger:
                return "Your turn! This is a baseball — pinch catch with Trigger.";
            case BallDropAction.Deflect:
                return "Your turn! This is a football — Grip and swing to deflect it away. Do not catch it.";
            default:
                return "Your turn! Catch this ball with Grip.";
        }
    }

    public static string WrongType(BallDropAction needed) =>
        "This ball needs to be " +
        (needed == BallDropAction.Deflect ? "deflected" : "caught") +
        ". Look at the ball type again before responding.";

    public static string Completion(int phase) => PracticeHandoff(phase);

    public static string GuidanceSummary(int phase, float rate)
    {
        if (rate >= 85f)
            return "Guidance: Strong interception — ready for Simulation when you are.";
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 3:
                return "Guidance: Recheck ball type — Grip catch, Trigger pinch, or Grip+swing deflect.";
            case 4:
                return "Guidance: Faster drops — recheck ball type, then Grip, Trigger, or deflect in time.";
            case 2:
                return "Guidance: Faster drops — prepare early and Grip as the ball reaches you.";
            default:
                return "Guidance: Watch the drop, move in, then hold Grip to catch.";
        }
    }
}
