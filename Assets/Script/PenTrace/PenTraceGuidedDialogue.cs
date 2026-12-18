/// <summary>Pen Trace Guided Dr. lines. Phase I Super Guided + legacy Phase II–IV lines.</summary>
public static class PenTraceGuidedDialogue
{
    public static string Welcome(int phase)
    {
        if (ProgressionConfig.ClampPhase(phase) <= 1)
        {
            return "Welcome to the Pen Tracing station. I will teach you how to choose a pen and draw on the path with your non-dominant hand. Take your time — this is a tutorial, not the full simulation.";
        }

        return "Good progress! This path includes curves, so pay attention to the direction of your movement. Keep your controller steady and follow the path as accurately as possible.";
    }

    public static string PenSelectDemoWatch =>
        "First, watch how to choose a pen. Any pen works — pencil, ballpen, or highlighter. For this demonstration I will pick up the pencil.";

    public static string PenSelectDemoDone =>
        "That is how you select a pen. Next you will walk to the first tracing table.";

    public static string ApproachTable1 =>
        "Please walk to Table 1 — the first tracing desk with the paper. We will not continue until you are standing at that table.";

    public static string AtTableReady =>
        "Good. You are at the table. Watch this demonstration of how to draw.";

    public static string DrawDemoWatch =>
        "Watch carefully. Press and hold Trigger with your index finger to draw. Move the pen tip along the path. Release Trigger to stop.";

    public static string DrawDemoDone =>
        "That was the drawing demonstration. Now it is your turn.";

    public static string PickAnyPen =>
        "Pick up any pen you like — pencil, ballpen, or highlighter — using your non-dominant hand. We stay here until you choose one.";

    public static string YourTurnDraw =>
        "Your turn. Trace the path carefully. Stay on the line from start to end. We repeat this step until you complete it accurately.";

    public static string TraceHerePrompt =>
        "Hold Trigger and follow the path.";

    public static string NiceTrace =>
        "Nice work. That path was accurate.";

    public static string NonDominant =>
        "Before we begin, please make sure you are using your highlighted non-dominant-hand controller. This exercise is designed to help you develop better control using that hand.";

    public static string DemoTrigger =>
        "First, pick up the pen. To begin drawing, press and hold the Trigger button using your index finger. While holding it, move your controller along the tracing path. Release the Trigger whenever you want to stop drawing.";

    public static string StraightPractice =>
        "Let's try a simple path first. Start at the highlighted point and follow the line until you reach the endpoint. Remember to keep your movements steady and controlled.";

    public static string CurvePractice =>
        "Good progress! This path includes curves, so pay attention to the direction of your movement. Keep your controller steady and follow the path as accurately as possible.";

    public static string OutsidePath =>
        "You're moving outside the tracing path. Try slowing down and guiding the pen back toward the line. Focus on accuracy rather than speed.";

    public static string OutsideCurve =>
        "Your pen has moved away from the designated path. Try adjusting your movement and carefully follow the curve.";

    public static string TriggerEarly =>
        "You stopped drawing before reaching the endpoint. Press and hold Trigger again to continue tracing.";

    public static string Completion(int phase) =>
        "Excellent work! You have completed the guided Pen Tracing activity. You can proceed to the Simulation when you are ready.";

    public static string GuidanceSummary(int phase, float avgDeviationMm) =>
        GuidedFlowAssist.WithFinalLine(GuidedFlowAssist.GuidanceSummaryText());

    public static string SpoonFeedIntro => DemoTrigger;
    public static string TestIntro => StraightPractice;
    public static string PracticeHandoff(int phase) => Completion(phase);
    public static string DemoCurve => CurvePractice;
    public static string DemoMulti => CurvePractice;
    public static string DemoTight => CurvePractice;
    public static string RetryPath => OutsidePath;
}
