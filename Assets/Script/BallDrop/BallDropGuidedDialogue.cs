/// <summary>Ball Drop Guided Dr. lines. Phase I Super Guided + legacy Phase II–IV lines.</summary>
public static class BallDropGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 3:
                return "You're making great progress! Now the balls will fall from different heights, and each type of ball needs a different response. You must identify the ball before choosing the correct action.";
            case 4:
                return "You have reached the advanced interception exercise! This time, you will perform two tasks at once. While you intercept the falling balls, a button prompt will appear in front of you. Press it before it disappears, but keep watching the balls.";
            case 2:
                return "Welcome back to Ball Drop. Drops are a bit faster now. I will teach you step by step before Simulation.";
            default:
                return "Welcome to the Ball Drop station. I will teach you how to catch falling balls with your non-dominant controller. Take your time — this is a tutorial, not the full simulation.";
        }
    }

    public static string TeachCatch(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            default:
                return "When a ball falls, move your non-dominant controller into its path. Press and hold Grip to catch it. Do not use your dominant hand.";
        }
    }

    public static string TryCatchGestureNow(int phase) =>
        "First, practice the catch gesture on your non-dominant controller. Squeeze and hold Grip. We will not continue until you complete this gesture.";

    public static string GestureHoldGrip =>
        "Squeeze and hold Grip on your non-dominant controller now. Keep Trigger released.";

    public static string GestureNote(ReactionLightInputNeed need)
    {
        switch (need)
        {
            case ReactionLightInputNeed.Trigger:
                return "HOLD\nTRIGGER";
            case ReactionLightInputNeed.Grip:
                return "HOLD\nGRIP";
            default:
                return "HOLD\nGRIP";
        }
    }

    public static string TeachStartButton =>
        "Good. Next, poke the green Start button. A Press Here note will mark it.";

    public static string PressStartNow =>
        "Now poke the Start button to continue.";

    public static string HandDemoWatch =>
        "Watch this demonstration. Keep your eyes on the hand and the falling ball.";

    public static string HandDemoCatch =>
        "Watch the Grip catch. The hand meets the ball and holds Grip.";

    public static string HandDemoMiss =>
        "If you miss, the ball falls past. Stay ready for the next drop.";

    public static string HandDemoDone =>
        "That was the demonstration. Next you will try a catch yourself.";

    public static string YourTurnCatch(int phase) =>
        "Your turn. Catch the ball with Grip using your non-dominant hand. We stay on this step until you succeed.";

    public static string CatchHerePrompt => "Catch with Grip.";

    public static string NonDominant =>
        "Before we begin, make sure you are using your highlighted non-dominant-hand controller. You will use this hand to catch the falling balls.";

    public static string DemoGrip(float speed) =>
        "Watch carefully. When the ball begins to fall, move your controller into its path. Then press and hold Grip with your middle finger to catch it. Try to do this before the ball reaches the bottom of the interception area.";

    public static string YourTurnGrip =>
        "Now it's your turn! The ball will fall from about 30 centimeters, and the release timing is unpredictable, so stay ready. Move your controller toward the ball and press and hold Grip to catch it.";

    public static string NiceCatch => "Nice catch! Keep it up.";

    public static string MissNoGrip =>
        "The ball was not caught. Press and hold Grip when your controller reaches the ball.";

    public static string MissTiming =>
        "The timing was off. Wait until the ball is close, then press Grip as it reaches your controller.";

    public static string MissBall =>
        "You missed that ball. That's okay! Watch the drop point and prepare for the next one.";

    public static string DemoTypes =>
        "Watch carefully. For volleyballs and basketballs, catch the ball by holding Grip. For baseballs, use Pinch Catch by pressing Trigger with your index finger. For footballs, don't catch them. Press Grip and swing your controller to deflect them away.";

    public static string TypePractice =>
        "Look closely at each ball before you respond. Identify its type, then use the matching action. Remember, not every ball needs the same response.";

    public static string CorrectType => "Correct! That was the right action for this ball.";

    public static string WrongAction =>
        "That's not the correct action for this ball. Check the ball type and use its assigned action.";

    public static string WrongType(BallDropAction needed) =>
        "This ball needs to be " + (needed == BallDropAction.Deflect ? "deflected" : "caught") +
        ". Look at the ball type again before responding.";

    public static string MissType =>
        "You missed that ball. Identify the type before responding, and be ready for the next one.";

    public static string DualDemo =>
        "Watch how I do both. First, identify the falling ball and use the correct action. At the same time, watch for the prompt and press it before it disappears.";

    public static string DualPractice =>
        "Let's try it! Keep your focus on the falling ball while staying aware of the prompt. Use the correct action for the ball, and respond to the prompt when it appears.";

    public static string BothTasks => "Excellent! You handled both tasks.";

    public static string MissedPrompt =>
        "You missed the prompt. Stay alert for the next one while you keep tracking the ball.";

    public static string MissBallWithPrompt =>
        "You missed the ball. Keep your eyes on it, even when the prompt appears.";

    public static string Completion(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Great job! You have completed the guided Phase II Ball Drop activity. You can proceed to the Simulation when you are ready.";
            case 3:
                return "Well done! You have completed the guided Phase III Ball Drop activity. You can proceed to the Simulation when you are ready.";
            case 4:
                return "Excellent work! You have completed the guided Phase IV Ball Drop activity. You can proceed to the Simulation when you are ready.";
            default:
                return "Great job. You finished the guided Ball Drop tutorial for this phase. You can proceed to the Simulation when you are ready.";
        }
    }

    public static string GuidanceSummary(int phase, float rate) =>
        GuidedFlowAssist.WithFinalLine(GuidedFlowAssist.GuidanceSummaryText());

    public static string SpoonFeedIntro => DemoGrip(1f);
    public static string TestIntro => YourTurnGrip;
    public static string PracticeHandoff(int phase) => Completion(phase);
    public static string DemoFaster => DemoGrip(1.5f);
    public static string DemoTypesNew => DemoTypes;
    public static string DemoFasterTypes => DualDemo;
}
