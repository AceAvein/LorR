using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Guided Ball Drop VO — Resources/Voices/BallDropGuided/{id}.mp3
/// Phase I clips; lookup by exact dialogue line.
/// </summary>
public static class BallDropGuidedVoices
{
    const string ResourceFolder = "Voices/BallDropGuided/";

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
        Map(BallDropGuidedDialogue.Welcome(1), "bd_g_p1_welcome");
        Map(BallDropGuidedDialogue.TeachCatch(1), "bd_g_p1_teach_catch");
        Map(BallDropGuidedDialogue.TryCatchGestureNow(1), "bd_g_p1_try_gesture");
        Map(BallDropGuidedDialogue.GestureHoldGrip, "bd_g_p1_hold_grip");
        Map(BallDropGuidedDialogue.TeachStartButton, "bd_g_p1_teach_start");
        Map(BallDropGuidedDialogue.PressStartNow, "bd_g_p1_press_start");
        Map(BallDropGuidedDialogue.HandDemoWatch, "bd_g_p1_demo_watch");
        Map(BallDropGuidedDialogue.HandDemoCatch, "bd_g_p1_demo_catch");
        Map(BallDropGuidedDialogue.HandDemoMiss, "bd_g_p1_demo_miss");
        Map(BallDropGuidedDialogue.HandDemoDone, "bd_g_p1_demo_done");
        Map(BallDropGuidedDialogue.YourTurnCatch(1), "bd_g_p1_your_turn");
        Map(BallDropGuidedDialogue.CatchHerePrompt, "bd_g_p1_catch_here");
        Map(BallDropGuidedDialogue.NiceCatch, "bd_g_p1_nice_catch");
        Map(BallDropGuidedDialogue.Completion(1), "bd_g_p1_completion");
        // Phase I fail / retry
        Map(BallDropGuidedDialogue.MissNoGrip, "bd_g_p1_miss_no_grip");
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
            Debug.LogWarning("[BallDropGuidedVoices] Missing clip: Resources/" + ResourceFolder + clipId);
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

        GameObject host = GameObject.Find("BallDropGuidedVoices");
        if (host == null)
        {
            host = new GameObject("BallDropGuidedVoices");
            if (BallDropGuidedLesson.Instance != null)
                host.transform.SetParent(BallDropGuidedLesson.Instance.transform, false);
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
