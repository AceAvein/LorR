/// <summary>Canon Ball Drop Guided lines (Flow + Dialogue, new section).</summary>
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
            default:
                return "Welcome to the Ball Drop station! In this activity, balls will be released at unpredictable times, and your task is to react and catch them using your non-dominant hand. Pay close attention to the ball and get ready to respond as soon as it begins to fall.";
        }
    }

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

    public static string CorrectType => "Correct! That was the right action for that ball.";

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
                return "Great job! You have completed the guided Phase II Ball Drop activity. Your interception success rate and missed balls have been recorded. Let's review your results.";
            case 3:
                return "Well done! You have completed the guided Phase III Ball Drop activity. Your interception accuracy, correct actions, and missed balls have been recorded. Let's review your results.";
            case 4:
                return "Excellent work! You have completed the guided Phase IV Ball Drop activity. Your interception accuracy, missed balls, and prompt responses have been recorded. Let's review your results.";
            default:
                return "Great job! You have completed the guided Phase I Ball Drop activity. Your interception success rate and missed balls have been recorded. Let's review your results.";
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
