/// <summary>Canon Pen Trace Guided lines (Flow + Dialogue + phase rules).</summary>
public static class PenTraceGuidedDialogue
{
    public static string Welcome(int phase)
    {
        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Phase II Pen Trace. NEW: narrower guide — corners, S-curves, and staying centered.";
            case 3:
                return "Phase III Pen Trace. NEW: multidirectional paths — some need more than one pass.";
            case 4:
                return "Phase IV Pen Trace. NEW: tight high-fidelity guide — prioritize accuracy. Aim for ≤ 1.0 mm average deviation in Simulation later.";
            default:
                return "Phase I Pen Trace. Welcome! You will train precision with your non-dominant hand. Let me guide you first.";
        }
    }

    public static string NonDominant =>
        "Before we begin, use your highlighted non-dominant-hand controller. The pencil will be placed on that hand.";

    public static string SpoonFeedIntro =>
        "First I will spoon-feed you. Follow every step — I will tell you exactly how to move along the path.";

    public static string TestIntro =>
        "Now a short test. Same skill — shorter coaching. Show me you remember.";

    public static string PracticeHandoff(int phase) =>
        "Great. Next is the full Phase " + ProgressionConfig.ClampPhase(phase) +
        " practice set across three desks. I will keep correcting you if needed.";

    public static string DemoTrigger =>
        "Hold TRIGGER on the same controller as the pencil to draw. Release TRIGGER to stop. Stay on the green line.";

    public static string DemoCurve =>
        "Follow the curve direction carefully. Slow down at bends so your tip stays inside the guide.";

    public static string DemoMulti =>
        "Paths may reverse or stack. Keep pressure steady and finish every pass before you stop.";

    public static string DemoTight =>
        "Move slowly and precisely. Small deviations add up — stay centered in the narrow guide.";

    public static string YourTurnStraight =>
        "Your turn! Trace this straight path from Start to End while holding TRIGGER. Stay on the guide.";

    public static string YourTurnCurve =>
        "Your turn! Trace this gentle curve from Start to End. Hold TRIGGER the whole way.";

    public static string YourTurnCorner =>
        "Your turn! Trace this corner path. Slow down at the bend, then continue to End.";

    public static string YourTurnScurve =>
        "Your turn! Trace this S-curve smoothly from Start to End.";

    public static string YourTurnMulti =>
        "Your turn! Complete this multidirectional path — finish every pass to End.";

    public static string YourTurnTight =>
        "Your turn! Trace this complex path carefully inside the tight guide.";

    public static string OutsidePath =>
        "You drifted off the path. Slow down, return to the green line, and continue.";

    public static string TriggerEarly =>
        "You released TRIGGER too early. Hold TRIGGER again and keep tracing to the End marker.";

    public static string RetryPath =>
        "Stay on the line and finish at End. Try that path again.";

    public static string Completion(int phase) => PracticeHandoff(phase);

    public static string GuidanceSummary(int phase, float avgDeviationMm)
    {
        if (avgDeviationMm > 0f && avgDeviationMm <= 1.0f)
            return "Guidance: Excellent accuracy — ready for Simulation when you are.";

        switch (ProgressionConfig.ClampPhase(phase))
        {
            case 2:
                return "Guidance: Slow at corners and S-curves; keep the tip centered in the narrower guide.";
            case 3:
                return "Guidance: Finish every pass; steady the controller through direction changes.";
            case 4:
                return "Guidance: Trace slowly inside the tight guide — aim for ≤ 1.0 mm average deviation.";
            default:
                return "Guidance: Hold TRIGGER, stay on the green line, and finish at End.";
        }
    }
}
