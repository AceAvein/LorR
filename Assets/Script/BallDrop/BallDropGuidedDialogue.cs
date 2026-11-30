/// <summary>Canon Ball Drop Guided lines (Flow + Dialogue).</summary>
public static class BallDropGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Welcome back to Ball Drop — Phase II. Balls fall faster now. Catch with Grip using your non-dominant hand.";
            case 3:
                return "Phase III Ball Drop. Different balls need different actions: Grip catch, Trigger pinch, or Grip+swing deflect.";
            case 4:
                return "Phase IV Ball Drop. Same ball-type rules, plus a quick on-screen distractor prompt while you intercept.";
            default:
                return "Welcome to the Ball Drop station! Balls will drop unpredictably. Catch them with your non-dominant hand using Grip.";
        }
    }

    public static string NonDominant =>
        "Before we begin, make sure you are using your highlighted non-dominant-hand controller.";

    public static string DemoGrip(float speed) =>
        "Watch carefully. When the ball begins to fall at about " + speed.ToString("0.0") +
        " meters per second, move your controller into its path. Then press and hold Grip with your middle finger to catch it.";

    public static string YourTurnGrip =>
        "Now it's your turn! Stay ready. Move your controller toward the ball and press and hold Grip to catch it.";

    public static string MissNoGrip =>
        "The ball was not caught. Press and hold Grip when your controller reaches the ball.";

    public static string MissTiming =>
        "The timing was off. Wait until the ball is close, then press Grip as it reaches your controller.";

    public static string DemoTypes =>
        "Watch carefully. For volleyballs and basketballs, catch with Grip. For baseballs, use Trigger pinch. For footballs, do not catch — press Grip and swing to deflect.";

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

    public static string DemoDistractor =>
        "Watch carefully. While you intercept the ball, a quick prompt may appear. Respond to it without losing focus on the drop.";

    public static string YourTurnDistractor =>
        "Your turn! Catch or deflect correctly, and hit the distractor prompt if it appears.";

    public static string Completion(int phase) =>
        "Great job! You have completed the guided Phase " + ProgressionConfig.ClampPhase(phase) +
        " Ball Drop activity. Next is a full practice set — I will keep correcting you.";

    public static string GuidanceSummary(int phase, float rate)
    {
        if (rate >= 85f)
            return "Guidance: Strong interception — ready for Simulation when you are.";
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 3:
                return "Guidance: Recheck ball type — Grip catch, Trigger pinch, or Grip+swing deflect.";
            case 4:
                return "Guidance: Keep eyes on the ball first, then tap the distractor promptly.";
            case 2:
                return "Guidance: Faster drops — prepare early and Grip as the ball reaches you.";
            default:
                return "Guidance: Watch the drop, move in, then hold Grip to catch.";
        }
    }
}
