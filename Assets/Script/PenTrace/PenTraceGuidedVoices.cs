using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Guided Pen Trace VO — Resources/Voices/PenTraceGuided/{id}.mp3
/// Phase I clips; lookup by exact dialogue line.
/// </summary>
public static class PenTraceGuidedVoices
{
    const string ResourceFolder = "Voices/PenTraceGuided/";

    static readonly Dictionary<string, string> LineToClipId = new Dictionary<string, string>();
    static readonly Dictionary<string, AudioClip> ClipCache = new Dictionary<string, AudioClip>();
    static AudioSource speaker;
    static bool mapBuilt;

    static void EnsureMap()
    {
        if (mapBuilt)
            return;
        mapBuilt = true;

        // Phase I main flow
        Map(PenTraceGuidedDialogue.Welcome(1), "pt_g_p1_welcome");
        Map(PenTraceGuidedDialogue.PenSelectDemoWatch, "pt_g_p1_pen_demo_watch");
        Map(PenTraceGuidedDialogue.PenSelectDemoDone, "pt_g_p1_pen_demo_done");
        Map(PenTraceGuidedDialogue.ApproachTable1, "pt_g_p1_approach_table");
        Map(PenTraceGuidedDialogue.AtTableReady, "pt_g_p1_at_table");
        Map(PenTraceGuidedDialogue.DrawDemoWatch, "pt_g_p1_draw_demo_watch");
        Map(PenTraceGuidedDialogue.DrawDemoDone, "pt_g_p1_draw_demo_done");
        Map(PenTraceGuidedDialogue.PickAnyPen, "pt_g_p1_pick_pen");
        Map(PenTraceGuidedDialogue.YourTurnDraw, "pt_g_p1_your_turn");
        Map(PenTraceGuidedDialogue.TraceHerePrompt, "pt_g_p1_trace_here");
        Map(PenTraceGuidedDialogue.NiceTrace, "pt_g_p1_nice_trace");
        Map(PenTraceGuidedDialogue.Completion(1), "pt_g_p1_completion");
        // Phase I fail / retry
        Map(PenTraceGuidedDialogue.OutsidePath, "pt_g_p1_outside_path");
    }

    static void Map(string line, string clipId)
    {
        if (string.IsNullOrEmpty(line) || string.IsNullOrEmpty(clipId))
            return;
        LineToClipId[line] = clipId;
    }

    public static AudioClip ClipForLine(string line)
    {
        EnsureMap();
        if (string.IsNullOrEmpty(line))
            return null;
        if (!LineToClipId.TryGetValue(line, out string id))
            return null;
        return Load(id);
    }

    static AudioClip Load(string clipId)
    {
        if (ClipCache.TryGetValue(clipId, out AudioClip cached) && cached != null)
            return cached;

        AudioClip clip = Resources.Load<AudioClip>(ResourceFolder + clipId);
        if (clip != null)
            ClipCache[clipId] = clip;
        else
            Debug.LogWarning("[PenTraceGuidedVoices] Missing clip: Resources/" + ResourceFolder + clipId);
        return clip;
    }

    public static void Play(AudioClip clip)
    {
        if (clip == null)
            return;
        EnsureSpeaker();
        speaker.Stop();
        speaker.clip = clip;
        if (clip.loadState != AudioDataLoadState.Loaded)
            clip.LoadAudioData();
        speaker.Play();
    }

    public static void Stop()
    {
        if (speaker != null && speaker.isPlaying)
            speaker.Stop();
    }

    public static bool IsPlaying => speaker != null && speaker.isPlaying;

    static void EnsureSpeaker()
    {
        if (speaker != null)
            return;

        GameObject host = GameObject.Find("PenTraceGuidedVoices");
        if (host == null)
        {
            host = new GameObject("PenTraceGuidedVoices");
            if (PenTraceGuidedLesson.Instance != null)
                host.transform.SetParent(PenTraceGuidedLesson.Instance.transform, false);
        }

        speaker = host.GetComponent<AudioSource>();
        if (speaker == null)
            speaker = host.AddComponent<AudioSource>();
        speaker.playOnAwake = false;
        speaker.spatialBlend = 0f;
        speaker.loop = false;
        speaker.volume = 1f;
    }
}
