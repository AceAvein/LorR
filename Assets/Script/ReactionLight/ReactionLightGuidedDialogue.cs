/// <summary>Super-Guided Reaction Light Dr. lines (Talk bubble). Keep short for POV.</summary>
public static class ReactionLightGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Welcome back to Reaction Light. In this phase, green and blue lights need different controller inputs. I will teach you step by step.";
            case 3:
                return "Welcome back. This phase is faster, and each light still needs the correct Grip or Trigger response. Follow each step carefully.";
            case 4:
                return "Welcome to the advanced Reaction Light tutorial. Color and side together choose Grip or Trigger, and some lights are distractions. We will go step by step.";
            default:
                return "Welcome to the Reaction Light station. I will teach you how to poke the lights with your non-dominant controller. Take your time — this is a tutorial, not the full simulation.";
        }
    }

    public static string TeachPoke(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
            case 3:
                return "When a light turns green, squeeze Grip and poke it. When a light turns blue, squeeze Trigger and poke it. Use your non-dominant hand only.";
            case 4:
                return "Match color and side to the correct input: Blue left uses Trigger, Blue right uses Grip, Green left uses Grip, Green right uses Trigger. Ignore distraction lights.";
            default:
                return "Watch the board. When a light turns green, poke it with your non-dominant controller tip while holding Grip or Trigger. Do not poke red lights.";
        }
    }

    /// <summary>Step 2 — practice the controller gesture first (no board poke yet).</summary>
    public static string TryPokeGestureNow(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
            case 3:
                return "First, practice on your non-dominant controller. Squeeze Grip alone, then Trigger alone. Hold each until I confirm. We will not continue until you get both.";
            case 4:
                return "First, practice the controller gestures. Squeeze Grip, then Trigger, on your non-dominant hand. Hold each until I confirm before we move on.";
            default:
                return "First, practice the poke gesture on your non-dominant controller. Squeeze Grip or Trigger and hold it. We will not continue until you complete this gesture.";
        }
    }

    public static string GestureGripOrTrigger =>
        "Hold Grip or Trigger on your non-dominant controller now.";

    public static string GestureGripOnly =>
        "Squeeze and hold Grip now. Keep Trigger released.";

    public static string GestureTriggerOnly =>
        "Squeeze and hold Trigger now. Keep Grip released.";

    public static string GestureNote(ReactionLightInputNeed need)
    {
        switch (need)
        {
            case ReactionLightInputNeed.Trigger:
                return "HOLD\nTRIGGER";
            case ReactionLightInputNeed.Grip:
                return "HOLD\nGRIP";
            default:
                return "HOLD\nGRIP or TRIGGER";
        }
    }

    public static string TeachStartButton =>
        "Good. Next, you must poke the green Start button on the console. A note will mark it so you know where to press.";

    public static string PressStartNow =>
        "Now poke the green Start button to continue. The note says Press the button here to start.";

    public static string YourTurnPoke(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
            case 3:
                return "Your turn. Poke the lit target using the correct input. We will not continue until you get it right.";
            case 4:
                return "Your turn. Poke the correct active target with the mapped input, and ignore distractions. We stay on this step until you succeed.";
            default:
                return "Your turn. Poke the green light. We will stay on this step until you do it correctly.";
        }
    }

    public static string PokeHerePrompt => "Poke here.";
    public static string PokeGripPrompt => "Poke here with Grip.";
    public static string PokeTriggerPrompt => "Poke here with Trigger.";
    public static string PokeMappedPrompt => "Poke here with the mapped input.";

    public static string HandDemoWatch =>
        "Watch this demonstration. Keep your eyes on the hand and the lights.";

    public static string HandDemoGreen =>
        "Green is correct. Watch the poke.";

    public static string HandDemoRedWrong =>
        "Red is wrong. Do not poke red lights.";

    public static string HandDemoGrip =>
        "Green needs Grip. Watch the fist and poke.";

    public static string HandDemoTrigger =>
        "Blue needs Trigger. Watch the Trigger squeeze and poke.";

    public static string HandDemoMapped =>
        "Watch how color and side choose Grip or Trigger.";

    public static string HandDemoDone =>
        "That was the demonstration. Next you will try it yourself.";

    public static string BallNote(ReactionLightInputNeed need, bool leftSide = false, bool rightSide = false)
    {
        switch (need)
        {
            case ReactionLightInputNeed.Trigger:
                if (leftSide)
                    return "POKE HERE\nTRIGGER\n(left)";
                if (rightSide)
                    return "POKE HERE\nTRIGGER\n(right)";
                return "POKE HERE\nTRIGGER";
            case ReactionLightInputNeed.Grip:
                if (leftSide)
                    return "POKE HERE\nGRIP\n(left)";
                if (rightSide)
                    return "POKE HERE\nGRIP\n(right)";
                return "POKE HERE\nGRIP";
            default:
                return "POKE HERE";
        }
    }

    public static string DistractorNote => "IGNORE\n(distraction)";

    public static string StartButtonNote => "Press the button\nhere to start";

    public static string WrongTarget =>
        "That was not the active target. Look for the lit light and poke only that one.";

    public static string MissedPhase1 =>
        "You missed the green light. Try again — poke the green target.";

    public static string WrongInput =>
        "Wrong controller input. Check Grip versus Trigger, then try again.";

    public static string WrongInputPhase3 =>
        "That response was incorrect. Check the light and its assigned input, then try again.";

    public static string Missed =>
        "You missed that target. Stay ready and try again.";

    public static string MissedPhase3 =>
        "You missed that target. Try again on the same step.";

    public static string Distraction =>
        "That light was only a distraction. Wait for the correct active target.";

    public static string WrongInputPhase4 =>
        "Wrong mapping. Check color and side, then try again.";

    public static string MissedPhase4 =>
        "You missed that target. Try the same step again.";

    public static string Completion(int phase) =>
        "Great job. You finished the guided Reaction Light tutorial for this phase. You can proceed to the Simulation when you are ready.";

    public static string GuidanceSummary(int phase, float accuracy) =>
        GuidedFlowAssist.WithFinalLine(GuidedFlowAssist.GuidanceSummaryText());

    // Compatibility aliases used by older call sites / smoke tests.
    public static string NonDominant => TeachPoke(1);
    public static string DemoBasic => TeachPoke(1);
    public static string HandDemoIntro(int phase) => HandDemoWatch;
    public static string Phase1IntroPractice => YourTurnPoke(1);
    public static string YourTurnBasic => YourTurnPoke(1);
    public static string DemoTwoColor => TeachPoke(2);
    public static string Phase2Practice => YourTurnPoke(2);
    public static string DemoMulti => TeachPoke(3);
    public static string Phase3Practice => YourTurnPoke(3);
    public static string DemoColorPosition => TeachPoke(4);
    public static string Phase4Practice => YourTurnPoke(4);
    public static string SpoonFeedIntro => TeachPoke(1);
    public static string TestIntro => YourTurnPoke(1);
    public static string PracticeHandoff(int phase) => Completion(phase);
    public static string YourTurnTrigger => PokeTriggerPrompt;
    public static string YourTurnGrip => PokeGripPrompt;
    public static string YourTurnMapped(string hint) => PokeMappedPrompt;
}
