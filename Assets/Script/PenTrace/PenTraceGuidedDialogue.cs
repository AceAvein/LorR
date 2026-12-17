/// <summary>Canon Pen Trace Guided lines (Flow + Dialogue, new section).</summary>
public static class PenTraceGuidedDialogue
{
    public static string Welcome(int phase)
    {
        if (ProgressionConfig.ClampPhase(phase) <= 1)
        {
            return "Welcome to the Pen Tracing station! Today, we will focus on developing your precision and movement control using your non-dominant hand. You will be tracing different paths on the paper. Let me guide you through the activity first.";
        }

        return "Good progress! This path includes curves, so pay attention to the direction of your movement. Keep your controller steady and follow the path as accurately as possible.";
    }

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
        "Excellent work! You have completed the guided Pen Tracing activity. Your path accuracy, deviation, and completion time have been recorded. Let's review your results.";

    public static string GuidanceSummary(int phase, float avgDeviationMm) =>
        GuidedFlowAssist.WithFinalLine(GuidedFlowAssist.GuidanceSummaryText());

    // Kept for any leftover callers; Flow does not use spoon-feed labels.
    public static string SpoonFeedIntro => DemoTrigger;
    public static string TestIntro => StraightPractice;
    public static string PracticeHandoff(int phase) => Completion(phase);
    public static string DemoCurve => CurvePractice;
    public static string DemoMulti => CurvePractice;
    public static string DemoTight => CurvePractice;
    public static string RetryPath => OutsidePath;
}
