using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PathManager : MonoBehaviour
{
    public Transform penTip;
    public LineRenderer tracePath;
    public Transform traceEnd;
    public GameObject finishedScreen;
    public TMP_Text averageAccuracyText;
    public PatternManager patternManager;

    public float traceDistance = 0.08f;
    public float followDistance = 0.2f;
    public float lookAhead = 0.3f;
    public float guideWorldWidth = 0.022f;

    const float ScoreSpacing = 0.004f;
    const float PerfectDistance = 0.007f;

    float progress;
    float totalLength;
    float roundScoreSum;
    int roundPatterns;
    float patternStartTime;
    bool patternScored;
    bool patternCompleted;
    bool offPathLatched;
    public static event Action PatternReachedEnd;
    public static event Action GuidedOffPath;

    LineRenderer coloredPath;
    readonly List<Vector3> points = new List<Vector3>();
    readonly List<Vector3> ink = new List<Vector3>();
    readonly List<FinishedPattern> finished = new List<FinishedPattern>();

    // Progress "loading" look: drawn = green, tip = yellow, remaining = gray.
    static readonly Color DoneColor = new Color(0.2f, 0.85f, 0.35f);
    static readonly Color CurrentColor = new Color(1f, 0.92f, 0.25f);
    static readonly Color RemainingColor = new Color(0.55f, 0.55f, 0.55f);

    void Update()
    {
        if (GamePauseMenu.IsFrozen || patternCompleted || penTip == null || tracePath == null)
            return;

        RebuildPath();
        PaintGuide();

        if (totalLength <= 0.01f)
            return;

        PenTrail trail = PenTrail.Active;
        if (trail == null || !trail.IsDrawing())
        {
            SideFeedbackIndicator.HoldWrong(false);
            return;
        }

        TracingBoardSurface board = TracingBoardSurface.Current;
        Vector3 tip = penTip.position;
        if (board != null && !board.TryProject(tip, out tip))
            return;

        RecordInk(tip);
        bool offPath = DistanceToCurrentPath(tip) > OffPathCueDistance();
        SideFeedbackIndicator.HoldWrong(offPath);
        if (IsGuidedTrace() && offPath)
        {
            if (!offPathLatched)
            {
                offPathLatched = true;
                ResetCurrentLine(true);
                SideFeedbackIndicator.HoldWrong(true);
                GuidedOffPath?.Invoke();
            }

            return;
        }

        if (!offPath)
            offPathLatched = false;

        TryAdvance(tip);
        if (patternManager != null)
            patternManager.CheckStars(tip);

        if (progress >= totalLength - 0.01f)
        {
            progress = totalLength;
            PaintGuide();
            patternCompleted = true;
            SideFeedbackIndicator.HoldWrong(false);
            ShowFinishCue();
            PatternReachedEnd?.Invoke();

            // Lesson shell / legacy Guided scene: wait for lesson handler.
            if (patternManager != null && patternManager.GuidedLessonShellActive)
                return;
            if (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !PenTraceGuidedMode.IsActive)
                return;

            StartCoroutine(PatternComplete());
        }
    }

    void RebuildPath()
    {
        points.Clear();
        totalLength = 0f;

        for (int i = 0; i < tracePath.positionCount; i++)
        {
            Vector3 point = tracePath.GetPosition(i);
            if (!tracePath.useWorldSpace)
                point = tracePath.transform.TransformPoint(point);

            if (points.Count > 0)
                totalLength += Vector3.Distance(points[points.Count - 1], point);

            points.Add(point);
        }
    }

    void TryAdvance(Vector3 point)
    {
        float limit = Mathf.Min(progress + LookAheadDistance(), totalLength);
        float walked = 0f;
        float bestDistance = float.MaxValue;
        float bestAlong = progress;
        bool found = false;

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector3 start = points[i];
            Vector3 end = points[i + 1];
            float segmentLength = Vector3.Distance(start, end);
            float segmentStart = walked;
            float segmentEnd = walked + segmentLength;
            float from = Mathf.Max(segmentStart, progress);
            float to = Mathf.Min(segmentEnd, limit);

            if (segmentLength > 0.0001f && to >= from)
            {
                Vector3 windowStart = Vector3.Lerp(start, end, (from - segmentStart) / segmentLength);
                Vector3 windowEnd = Vector3.Lerp(start, end, (to - segmentStart) / segmentLength);
                Vector3 closest = ClosestPointOnLine(point, windowStart, windowEnd);
                float distance = Vector3.Distance(point, closest);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    float along = Vector3.Dot(closest - start, end - start) / (segmentLength * segmentLength);
                    bestAlong = segmentStart + Mathf.Clamp01(along) * segmentLength;
                    found = true;
                }
            }

            walked = segmentEnd;
        }

        float allowed = AllowedPathDistance();

        if (found && bestDistance <= allowed && bestAlong > progress)
            progress = bestAlong;
    }

    bool IsGuidedTrace()
    {
        return (patternManager != null && patternManager.GuidedLessonShellActive) ||
               PenTraceGuidedMode.IsActive ||
               (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !PenTraceGuidedMode.IsActive);
    }

    float AllowedPathDistance()
    {
        // Guided must stay on the designated visible line, not a 45 mm follow window.
        if (IsGuidedTrace())
            return OffPathCueDistance();

        return followDistance;
    }

    float LookAheadDistance()
    {
        // Guided progress follows the current stretch of the designated line.
        if (IsGuidedTrace())
            return traceDistance;

        return lookAhead;
    }

    float OffPathCueDistance()
    {
        // Outside the visible guide line, not the wider progress-follow window.
        return Mathf.Max(0.004f, guideWorldWidth * 0.5f);
    }

    float DistanceToCurrentPath(Vector3 point)
    {
        if (points.Count == 0)
            return float.MaxValue;
        if (points.Count == 1)
            return Vector3.Distance(OnBoard(point), OnBoard(points[0]));

        Vector3 tip = OnBoard(point);
        float limit = Mathf.Min(progress + LookAheadDistance(), totalLength);
        float walked = 0f;
        float best = float.MaxValue;
        bool found = false;

        for (int i = 0; i < points.Count - 1; i++)
        {
            Vector3 start = OnBoard(points[i]);
            Vector3 end = OnBoard(points[i + 1]);
            float segmentLength = Vector3.Distance(start, end);
            float segmentStart = walked;
            float segmentEnd = walked + segmentLength;
            float from = Mathf.Max(segmentStart, progress);
            float to = Mathf.Min(segmentEnd, limit);

            if (segmentLength > 0.0001f && to >= from)
            {
                Vector3 windowStart = Vector3.Lerp(start, end, (from - segmentStart) / segmentLength);
                Vector3 windowEnd = Vector3.Lerp(start, end, (to - segmentStart) / segmentLength);
                Vector3 closest = ClosestPointOnLine(tip, windowStart, windowEnd);
                float distance = Vector3.Distance(tip, closest);
                if (distance < best)
                    best = distance;
                found = true;
            }

            walked = segmentEnd;
        }

        return found ? best : float.MaxValue;
    }

    void ShowFinishCue()
    {
        float score = ScoreCurrentPattern();
        if (score >= FinishCueScore())
            SideFeedbackIndicator.ShowCorrect();
        else
            SideFeedbackIndicator.ShowWrong();
    }

    float FinishCueScore()
    {
        bool guided = (patternManager != null && patternManager.GuidedLessonShellActive) ||
                      PenTraceGuidedMode.IsActive ||
                      (ModuleScenes.IsGuided(SceneManager.GetActiveScene().name) && !PenTraceGuidedMode.IsActive);
        if (!guided)
            return 70f;

        float minScore = 100f;
        PenTraceGuidedBeat[] beats = PenTraceGuidedBeats.ForPhase(PenTracePhaseConfig.ActivePhase);
        for (int i = 0; i < beats.Length; i++)
        {
            if (beats[i].minScore > 0f && beats[i].minScore < minScore)
                minScore = beats[i].minScore;
        }

        return minScore < 100f ? minScore : 85f;
    }

    void RecordInk(Vector3 point)
    {
        Vector3 onBoard = OnBoard(point);
        if (ink.Count > 0 && Vector3.Distance(ink[ink.Count - 1], onBoard) < 0.004f)
            return;

        ink.Add(onBoard);
    }

    public float ScoreCurrentPattern()
    {
        if (tracePath != null)
            RebuildPath();

        return ScoreUpTo(totalLength);
    }

    float ScoreUpTo(float length)
    {
        SamplePath(length, out float accuracy, out _, out _);
        return accuracy;
    }

    void SamplePath(float length, out float accuracy, out float avgDeviationMm, out float maxDeviationMm)
    {
        accuracy = 0f;
        avgDeviationMm = 0f;
        maxDeviationMm = 0f;

        if (points.Count < 2 || ink.Count == 0 || length <= 0.01f || totalLength <= 0.01f)
            return;

        List<Vector3> guide = new List<Vector3>(points.Count);
        for (int i = 0; i < points.Count; i++)
            guide.Add(OnBoard(points[i]));

        List<Vector3> traced = new List<Vector3>(ink.Count);
        for (int i = 0; i < ink.Count; i++)
            traced.Add(OnBoard(ink[i]));

        // Score the designated path length being measured (full line at completion).
        if (length < totalLength - 0.0001f)
            TrimGuide(guide, length);

        ScoreAgainstGuide(guide, traced, guideWorldWidth, out accuracy, out avgDeviationMm, out maxDeviationMm);
    }

    static void TrimGuide(List<Vector3> guide, float length)
    {
        if (guide.Count < 2 || length <= 0f)
            return;

        float walked = 0f;
        for (int i = 1; i < guide.Count; i++)
        {
            float segment = Vector3.Distance(guide[i - 1], guide[i]);
            if (walked + segment >= length)
            {
                float t = segment <= 0.0001f ? 0f : (length - walked) / segment;
                Vector3 end = Vector3.Lerp(guide[i - 1], guide[i], Mathf.Clamp01(t));
                guide.RemoveRange(i, guide.Count - i);
                guide.Add(end);
                return;
            }

            walked += segment;
        }
    }

    /// <summary>
    /// Bible: compare traced path vs reference path. Deviation in mm
    /// (1 Unity unit = 1 m → 0.001 = 1 mm). Checks both coverage of the
    /// designated line and whether the drawn ink stayed on that line.
    /// </summary>
    public static void ScoreAgainstGuide(
        IList<Vector3> guide,
        IList<Vector3> traced,
        float guideWorldWidth,
        out float accuracy,
        out float avgDeviationMm,
        out float maxDeviationMm)
    {
        accuracy = 0f;
        avgDeviationMm = 0f;
        maxDeviationMm = 0f;

        if (guide == null || traced == null || guide.Count < 2 || traced.Count == 0)
            return;

        float totalLength = PolylineLength(guide);
        if (totalLength <= 0.01f)
            return;

        float scoreSum = 0f;
        float errorSum = 0f;
        float maxError = 0f;
        int samples = 0;

        for (float distance = 0f; distance < totalLength; distance += ScoreSpacing)
        {
            AddSample(PointOnPolyline(guide, distance), traced, guideWorldWidth,
                ref scoreSum, ref errorSum, ref maxError, ref samples);
        }

        AddSample(PointOnPolyline(guide, totalLength), traced, guideWorldWidth,
            ref scoreSum, ref errorSum, ref maxError, ref samples);

        for (int i = 0; i < traced.Count; i++)
        {
            AddSample(traced[i], guide, guideWorldWidth,
                ref scoreSum, ref errorSum, ref maxError, ref samples);
        }

        if (samples == 0)
            return;

        accuracy = scoreSum / samples * 100f;
        avgDeviationMm = (errorSum / samples) * 1000f;
        maxDeviationMm = maxError * 1000f;
    }

    static void AddSample(
        Vector3 point,
        IList<Vector3> other,
        float guideWorldWidth,
        ref float scoreSum,
        ref float errorSum,
        ref float maxError,
        ref int samples)
    {
        float error = DistanceToPolyline(point, other);
        scoreSum += ClosenessFromError(error, guideWorldWidth);
        errorSum += error;
        if (error > maxError)
            maxError = error;
        samples++;
    }

    /// <summary>Record the current Guided (or leftover) trace so results can show real closeness.</summary>
    public void CommitCurrentPattern()
    {
        if (patternScored)
            return;
        if (ink.Count == 0 && progress <= 0.01f)
            return;

        if (tracePath != null)
            RebuildPath();

        float length = progress > 0.01f ? progress : totalLength;
        SamplePath(length, out float patternScore, out float avgMm, out float maxMm);
        RecordFinished(patternScore, avgMm, maxMm);
    }

    static float ClosenessFromError(float error, float guideWorldWidth)
    {
        float half = Mathf.Max(0.004f, guideWorldWidth * 0.5f);
        float perfect = Mathf.Min(PerfectDistance, half);
        float miss = half;
        if (miss <= perfect)
            miss = perfect + 0.001f;

        if (error <= perfect)
            return 1f;

        return 1f - Mathf.Clamp01((error - perfect) / (miss - perfect));
    }

    static float PolylineLength(IList<Vector3> line)
    {
        float length = 0f;
        for (int i = 1; i < line.Count; i++)
            length += Vector3.Distance(line[i - 1], line[i]);
        return length;
    }

    static Vector3 PointOnPolyline(IList<Vector3> line, float distance)
    {
        float walked = 0f;

        for (int i = 1; i < line.Count; i++)
        {
            float segment = Vector3.Distance(line[i - 1], line[i]);
            if (walked + segment >= distance || i == line.Count - 1)
            {
                float t = segment <= 0.0001f ? 0f : (distance - walked) / segment;
                return Vector3.Lerp(line[i - 1], line[i], Mathf.Clamp01(t));
            }

            walked += segment;
        }

        return line[line.Count - 1];
    }

    static float DistanceToPolyline(Vector3 point, IList<Vector3> line)
    {
        if (line.Count == 1)
            return Vector3.Distance(point, line[0]);

        float best = float.MaxValue;
        for (int i = 0; i < line.Count - 1; i++)
        {
            Vector3 closest = ClosestPointOnLine(point, line[i], line[i + 1]);
            float distance = Vector3.Distance(point, closest);
            if (distance < best)
                best = distance;
        }

        return best;
    }

    static Vector3 OnBoard(Vector3 point)
    {
        TracingBoardSurface board = TracingBoardSurface.Current;
        if (board == null)
            return point;

        return board.Project(point);
    }

    void PaintGuide()
    {
        if (tracePath == null || totalLength <= 0f)
            return;

        if (coloredPath != tracePath)
        {
            Shader shader = Shader.Find("Sprites/Default");
            if (shader != null)
                tracePath.material = new Material(shader);

            coloredPath = tracePath;
        }

        // White tint so gradient greens show correctly (never multiply with a green mat.color).
        if (tracePath.material != null)
            tracePath.material.color = Color.white;

        tracePath.widthCurve = AnimationCurve.Constant(0f, 1f, 1f);
        Vector3 lineScale = tracePath.transform.lossyScale;
        float widthScale = Mathf.Max(lineScale.x, Mathf.Max(lineScale.y, lineScale.z));
        float worldWidth = Mathf.Max(0.01f, guideWorldWidth);
        tracePath.widthMultiplier = worldWidth / Mathf.Max(widthScale, 0.0001f);
        tracePath.numCapVertices = 8;
        tracePath.numCornerVertices = 8;

        float covered = Mathf.Clamp01(progress / totalLength);
        Gradient gradient = new Gradient();

        if (covered >= 0.999f)
        {
            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(DoneColor, 0f),
                    new GradientColorKey(DoneColor, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f),
                });
        }
        else
        {
            float edge = Mathf.Clamp(covered, 0.001f, 0.98f);
            float band = Mathf.Min(edge + 0.02f, 0.99f);

            gradient.SetKeys(
                new[]
                {
                    new GradientColorKey(DoneColor, 0f),
                    new GradientColorKey(DoneColor, edge),
                    new GradientColorKey(CurrentColor, band),
                    new GradientColorKey(RemainingColor, 1f),
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f),
                });
        }

        tracePath.colorGradient = gradient;
    }

    static Vector3 ClosestPointOnLine(Vector3 point, Vector3 lineStart, Vector3 lineEnd)
    {
        Vector3 lineDirection = lineEnd - lineStart;
        float lineLengthSquared = lineDirection.sqrMagnitude;

        if (lineLengthSquared == 0f)
            return lineStart;

        float t = Vector3.Dot(point - lineStart, lineDirection) / lineLengthSquared;
        t = Mathf.Clamp01(t);
        return lineStart + lineDirection * t;
    }

    public float GetAccuracy()
    {
        float total = roundScoreSum;
        int count = roundPatterns;

        if (!patternScored && ink.Count > 0)
        {
            total += ScoreCurrentPattern();
            count++;
        }

        if (count == 0)
            return 0f;

        return total / count;
    }

    public void BeginPatternClock()
    {
        patternStartTime = Time.time;
    }

    public RoundReport BuildReport(float timeUsed, float timeLeft, bool deckCleared)
    {
        if (tracePath != null)
            RebuildPath();

        bool open = !patternScored && totalLength > 0.01f && progress > 0.01f;
        float avgSum = 0f;
        float maxMm = 0f;
        int sampleCount = finished.Count;

        for (int i = 0; i < finished.Count; i++)
        {
            FinishedPattern pattern = finished[i];
            avgSum += pattern.avgDeviationMm;
            if (pattern.maxDeviationMm > maxMm)
                maxMm = pattern.maxDeviationMm;
        }

        if (open)
        {
            SamplePath(progress, out _, out float openAvg, out float openMax);
            avgSum += openAvg;
            if (openMax > maxMm)
                maxMm = openMax;
            sampleCount++;
        }

        int patternTotal = patternManager != null ? patternManager.PatternTotal() : 30;
        if (PenTraceGuidedMode.IsActive && patternManager != null)
            patternTotal = Mathf.Max(1, patternManager.GuidedTraceTotal());
        else if (patternTotal <= 0)
            patternTotal = 30;

        int completed = finished.Count;
        if (PenTraceGuidedMode.IsActive)
        {
            completed = 0;
            float minScore = patternManager != null ? patternManager.GuidedMinScore() : 70f;
            for (int i = 0; i < finished.Count; i++)
            {
                if (finished[i].accuracy >= minScore)
                    completed++;
            }
            completed = Mathf.Min(completed, patternTotal);
        }

        RoundReport report = new RoundReport();
        report.accuracy = GetAccuracy();
        report.avgDeviationMm = sampleCount == 0 ? 0f : avgSum / sampleCount;
        report.maxDeviationMm = maxMm;
        report.patternsCompleted = completed;
        report.patternTotal = patternTotal;
        report.timeUsed = Mathf.Max(0, Mathf.RoundToInt(timeUsed));
        return report;
    }

    static float PatternPoints(FinishedPattern pattern)
    {
        float points = TierPoints(pattern.tier) * (pattern.accuracy / 100f);
        float par = ParSeconds(pattern.tier);
        float fraction = 0f;
        if (pattern.seconds < par)
            fraction = (par - pattern.seconds) / par;

        return points + points * 0.25f * fraction;
    }

    static int TierPoints(int tier)
    {
        if (tier == 0)
            return 10;

        if (tier == 1)
            return 20;

        return 30;
    }

    static float ParSeconds(int tier)
    {
        if (tier == 0)
            return 8f;

        if (tier == 1)
            return 12f;

        return 18f;
    }

    static string TierName(int tier)
    {
        // Desk set slot 0/1/2 within the active clinical phase.
        if (tier < 0)
            return "None";
        if (tier == 0)
            return "Set 1";
        if (tier == 1)
            return "Set 2";
        if (tier == 2)
            return "Set 3";
        return "None";
    }

    void RecordFinished(float accuracy, float avgDeviationMm, float maxDeviationMm)
    {
        if (patternScored || patternManager == null)
            return;

        FinishedPattern pattern = new FinishedPattern();
        pattern.tier = patternManager.CurrentTier();
        pattern.accuracy = accuracy;
        pattern.avgDeviationMm = avgDeviationMm;
        pattern.maxDeviationMm = maxDeviationMm;
        pattern.seconds = patternStartTime <= 0f ? 0f : Time.time - patternStartTime;
        pattern.starsGot = patternManager.StarsCollected();
        pattern.starsOnPattern = patternManager.StarsOnPattern();
        finished.Add(pattern);

        roundScoreSum += accuracy;
        roundPatterns++;
        patternScored = true;
    }

    IEnumerator PatternComplete()
    {
        SamplePath(totalLength, out float patternScore, out float avgMm, out float maxMm);
        RecordFinished(patternScore, avgMm, maxMm);
        PenSounds.PlayRating(patternScore);

        TracingTimer timer = FindFirstObjectByType<TracingTimer>(FindObjectsInactive.Include);
        if (timer != null)
            timer.ShowPatternRating(patternScore);

        if (averageAccuracyText != null)
            averageAccuracyText.text = "How close to the line: " + patternScore.ToString("F1") + "%";

        yield return new WaitForSeconds(1f);

        if (timer != null)
            timer.HideFeedback();

        // After Table 1 / Table 2 (all phases): clear pattern+ink, show move prompt, then next desk.
        // After Table 3 final pattern: clear pattern+ink before results.
        if (patternManager != null)
        {
            if (patternManager.NeedsNextTablePrompt())
                yield return patternManager.ShowNextTablePrompt(3.5f);
            else if (patternManager.DeckFinished())
                patternManager.HideTrainingPatternForSetPrompt();

            patternManager.NextPattern();
        }
    }

    public void ClearRound()
    {
        roundScoreSum = 0f;
        roundPatterns = 0;
        patternScored = false;
        finished.Clear();
        ink.Clear();
        offPathLatched = false;
    }

    /// <summary>Clear drawn ink + visible pen strokes (used before set-complete prompt / results).</summary>
    public void ClearInkOnly()
    {
        ink.Clear();
        progress = 0f;
        patternCompleted = true;
        coloredPath = null;
        offPathLatched = false;
        SideFeedbackIndicator.HoldWrong(false);
        if (PenTrail.Active != null)
            PenTrail.Active.ClearInk();
    }

    public void ResetPattern()
    {
        ResetCurrentLine(false);
    }

    /// <summary>II-B-15: restart the current Guided line. keepWrongCue leaves the red eye cue on.</summary>
    public void ResetCurrentLine(bool keepWrongCue)
    {
        progress = 0f;
        patternCompleted = false;
        patternScored = false;
        ink.Clear();
        if (!keepWrongCue)
        {
            offPathLatched = false;
            SideFeedbackIndicator.HoldWrong(false);
        }

        BeginPatternClock();

        if (PenTrail.Active != null)
            PenTrail.Active.ClearInk();

        RebuildPath();
        PaintGuide();
    }
}
