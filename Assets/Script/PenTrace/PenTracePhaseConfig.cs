using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pen Trace Phase I–IV on the same 3-desk scene.
/// Session flow stays Desk1→Desk2→Desk3 (3×3). Phase picks pattern family + guide width.
/// </summary>
public struct PenTracePhaseSettings
{
    public int phase;
    public float guideWidth;
    public string label;
}

public static class PenTracePhaseConfig
{
    // Protocol gap: exact mm widths not prescribed — scaled Easy→narrow for Phase IV.
    public const float WidthPhaseI = 0.022f;
    public const float WidthPhaseII = 0.016f;
    public const float WidthPhaseIII = 0.012f;
    public const float WidthPhaseIV = 0.008f;

    public static int ActivePhase =>
        ProgressionConfig.ClampPhase(ProgressionSessionContext.SelectedPhase);

    public static PenTracePhaseSettings Get(int phase)
    {
        phase = ProgressionConfig.ClampPhase(phase);
        switch (phase)
        {
            case 2:
                return new PenTracePhaseSettings { phase = 2, guideWidth = WidthPhaseII, label = "Phase II" };
            case 3:
                return new PenTracePhaseSettings { phase = 3, guideWidth = WidthPhaseIII, label = "Phase III" };
            case 4:
                return new PenTracePhaseSettings { phase = 4, guideWidth = WidthPhaseIV, label = "Phase IV" };
            default:
                return new PenTracePhaseSettings { phase = 1, guideWidth = WidthPhaseI, label = "Phase I" };
        }
    }

    public static string PhaseLabel(int phase) => Get(phase).label;

    public static float GuideWidth(int phase) => Get(phase).guideWidth;

    /// <summary>
    /// Build 3 set pools (3 recipes each) for the active phase.
    /// Set slots still map to TraceDesk 1/2/3; difficulty band is phase-wide.
    /// </summary>
    public static void BuildPhaseDeck(
        int phase,
        List<PenTraceRecipe> set1,
        List<PenTraceRecipe> set2,
        List<PenTraceRecipe> set3)
    {
        set1.Clear();
        set2.Clear();
        set3.Clear();
        phase = ProgressionConfig.ClampPhase(phase);

        List<PenTraceRecipe> pool = new List<PenTraceRecipe>(12);
        switch (phase)
        {
            case 2:
                // Narrower lines, curves, angles, circles/ovals
                Add(pool, 5, 1, 0.12f, 0.36f, 1, 2); // corner / angle
                Add(pool, 7, 1, 0.14f, 0.38f, 1, 2); // S-curve
                Add(pool, 4, 1, 0.14f, 0.36f, 1, 2); // hills / oval-ish
                Add(pool, 1, 3, 0.12f, 0.38f, 1, 2); // zigzag angles
                Add(pool, 3, 3, 0.12f, 0.36f, 1, 2); // steps
                Add(pool, 0, 3, 0.12f, 0.38f, 1, 2); // wave
                Add(pool, 7, 1, 0.16f, 0.40f, 1, 2);
                Add(pool, 5, 2, 0.12f, 0.38f, 1, 2);
                Add(pool, 4, 1, 0.16f, 0.40f, 1, 2);
                Add(pool, 1, 4, 0.12f, 0.40f, 1, 2);
                break;
            case 3:
                // Multidirectional: spirals-ish (multi-pass), irregular turns
                Add(pool, 0, 4, 0.14f, 0.40f, 2, 2);
                Add(pool, 1, 5, 0.12f, 0.40f, 2, 2);
                Add(pool, 3, 4, 0.12f, 0.40f, 2, 2);
                Add(pool, 7, 1, 0.14f, 0.42f, 2, 2);
                Add(pool, 5, 2, 0.12f, 0.40f, 2, 2);
                Add(pool, 0, 5, 0.12f, 0.42f, 2, 1);
                Add(pool, 1, 4, 0.12f, 0.42f, 2, 1);
                Add(pool, 3, 3, 0.12f, 0.42f, 2, 1);
                Add(pool, 7, 1, 0.16f, 0.42f, 2, 1);
                Add(pool, 4, 1, 0.14f, 0.42f, 2, 1);
                break;
            case 4:
                // Narrow high-fidelity complex (multi-pass, tight amp)
                Add(pool, 0, 3, 0.04f, 0.36f, 3, 1);
                Add(pool, 0, 4, 0.035f, 0.36f, 3, 1);
                Add(pool, 1, 4, 0.04f, 0.36f, 3, 1);
                Add(pool, 1, 5, 0.035f, 0.36f, 3, 1);
                Add(pool, 3, 3, 0.035f, 0.36f, 3, 1);
                Add(pool, 3, 4, 0.03f, 0.36f, 3, 1);
                Add(pool, 7, 1, 0.04f, 0.36f, 3, 1);
                Add(pool, 5, 2, 0.035f, 0.36f, 3, 1);
                Add(pool, 4, 1, 0.04f, 0.36f, 3, 1);
                Add(pool, 0, 5, 0.03f, 0.36f, 3, 1);
                break;
            default:
                // Phase I: wide straight + gentle curves
                Add(pool, 6, 0, 0.10f, 0.22f, 1, 3); // slope / straight-ish
                Add(pool, 0, 1, 0.08f, 0.22f, 1, 3); // gentle wave
                Add(pool, 0, 2, 0.07f, 0.22f, 1, 3);
                Add(pool, 5, 1, 0.08f, 0.22f, 1, 3); // gentle corner
                Add(pool, 6, 0, 0.10f, 0.20f, 1, 3);
                Add(pool, 0, 1, 0.09f, 0.20f, 1, 3);
                Add(pool, 4, 1, 0.08f, 0.22f, 1, 3); // soft hills
                Add(pool, 5, 0, 0.08f, 0.20f, 1, 3);
                Add(pool, 0, 2, 0.08f, 0.22f, 1, 3);
                Add(pool, 6, 0, 0.09f, 0.22f, 1, 3);
                break;
        }

        Shuffle(pool);
        int n = PenTraceBoards.PatternsPerSet;
        TakeInto(pool, set1, n);
        TakeInto(pool, set2, n);
        TakeInto(pool, set3, n);

        // If pool ran short, refill from start of pool.
        EnsureCount(set1, pool, n);
        EnsureCount(set2, pool, n);
        EnsureCount(set3, pool, n);
    }

    static void Add(List<PenTraceRecipe> list, int kind, int count, float amp, float span, int passes, int stars)
    {
        list.Add(new PenTraceRecipe
        {
            kind = kind,
            count = count,
            amp = amp,
            span = span,
            passes = Mathf.Max(1, passes),
            stars = Mathf.Clamp(stars, 0, 3)
        });
    }

    static void TakeInto(List<PenTraceRecipe> pool, List<PenTraceRecipe> dest, int count)
    {
        while (dest.Count < count && pool.Count > 0)
        {
            dest.Add(pool[pool.Count - 1]);
            pool.RemoveAt(pool.Count - 1);
        }
    }

    static void EnsureCount(List<PenTraceRecipe> dest, List<PenTraceRecipe> pool, int count)
    {
        int guard = 0;
        while (dest.Count < count && pool.Count > 0 && guard < 20)
        {
            dest.Add(pool[dest.Count % pool.Count]);
            guard++;
        }

        while (dest.Count < count)
        {
            dest.Add(new PenTraceRecipe
            {
                kind = 0,
                count = 2,
                amp = 0.1f,
                span = 0.22f,
                passes = 1,
                stars = 2
            });
        }
    }

    static void Shuffle(List<PenTraceRecipe> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            PenTraceRecipe tmp = list[i];
            list[i] = list[j];
            list[j] = tmp;
        }
    }
}

/// <summary>Public recipe DTO shared with PatternManager.</summary>
public struct PenTraceRecipe
{
    public int kind;
    public int count;
    public float amp;
    public float span;
    public int passes;
    public int stars;
}
