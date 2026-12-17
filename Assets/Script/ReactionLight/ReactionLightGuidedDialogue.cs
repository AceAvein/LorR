/// <summary>Canon Reaction Light Guided lines (Flow + Dialogue, new section).</summary>
public static class ReactionLightGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Good job! The lights will now appear more frequently, approximately every one and a half seconds. You will also encounter different controller inputs. Pay attention to the response mapping shown on the board before reacting.";
            case 3:
                return "You're making progress! The next exercise will be faster. Lights will appear approximately every 0.8 seconds, and different targets may require different responses. Stay focused and pay attention to each target's assigned action.";
            case 4:
                return "You have reached the most challenging reaction exercise. Lights may now appear every 0.5 seconds or faster. Some lights may serve as distractions, so you must identify the correct active target before responding. Remember, accuracy is just as important as speed.";
            default:
                return "Welcome to the Reaction Light station! In this activity, different lights will appear on the training board. Your task is to identify the active target and respond using your non-dominant controller. Focus on recognizing the correct target and responding as quickly and accurately as possible.";
        }
    }

    public static string NonDominant =>
        "Before we begin, make sure you are using your non-dominant-hand controller. You will use this controller throughout the reaction exercises.";

    public static string DemoBasic =>
        "When a light becomes active, quickly identify its location and respond using the assigned controller input. Pay attention to the instruction displayed on the board because different targets may require different responses in the later exercises.";

    public static string Phase1IntroPractice =>
        "Let's begin with a simple reaction exercise. One light will flash every three seconds. Watch the board carefully. When you see an active light, respond using the assigned controller input.";

    public static string YourTurnBasic =>
        "Now it's your turn! Wait for the light to appear and respond as quickly as you can. Make sure you select the active target.";

    public static string DemoTwoColor =>
        "Each active target may require a different controller input. Check the response mapping displayed on the board and use the assigned button when the target appears.";

    public static string Phase2Practice =>
        "Let's try a few targets. Identify the active light and check which controller input is assigned to it. Respond as quickly as possible without sacrificing accuracy.";

    public static string DemoMulti =>
        "Watch the training board carefully. Each target has its own assigned response. Identify the active target first, then use the correct controller input as quickly as possible.";

    public static string Phase3Practice =>
        "Get ready! Identify each active target and respond using the correct input. Try to maintain a balance between speed and accuracy.";

    public static string DemoColorPosition =>
        "Pay close attention to the training board. Not every light requires a response. Some lights are distractions, so make sure you identify the correct active target before pressing the assigned controller input.";

    public static string Phase4Practice =>
        "Let's put your reaction skills to the test! Focus on the active targets and ignore the distracting lights. Respond using the correct controller input as quickly and accurately as possible.";

    public static string WrongTarget =>
        "That was not the active target. Look carefully at the board and respond only when the correct light appears.";

    public static string MissedPhase1 =>
        "You missed the active target. Stay focused and prepare for the next light.";

    public static string WrongInput =>
        "That was the wrong controller input. Review the response mapping and use the assigned button for the next target.";

    public static string WrongInputPhase3 =>
        "That response was incorrect. Check the target and its assigned controller input before responding to the next light.";

    public static string Missed =>
        "You missed that target. Stay alert and prepare for the next light.";

    public static string MissedPhase3 =>
        "You missed that target. Stay alert and prepare for the next active light.";

    public static string Distraction =>
        "That light was only a distraction. Wait for the correct active target before responding.";

    public static string WrongInputPhase4 =>
        "That was the wrong response. Pay attention to the target's assigned input and try again on the next light.";

    public static string MissedPhase4 =>
        "You missed that target. Stay focused and prepare for the next one.";

    public static string Completion(int phase) =>
        "Great job! You have completed the guided Reaction Light activity. Your reaction time, response accuracy, and missed targets have been recorded. Let's review your results.";

    public static string GuidanceSummary(int phase, float accuracy) =>
        GuidedFlowAssist.WithFinalLine(GuidedFlowAssist.GuidanceSummaryText());

    public static string SpoonFeedIntro => DemoBasic;
    public static string TestIntro => YourTurnBasic;
    public static string PracticeHandoff(int phase) => Completion(phase);
    public static string YourTurnTrigger => Phase2Practice;
    public static string YourTurnGrip => Phase2Practice;
    public static string YourTurnMapped(string hint) => Phase4Practice;
}
