using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Guided Reaction Light VO — Resources/Voices/ReactionLightGuided/{id}.mp3
/// Phase I clips wired first; lookup by exact dialogue line.
/// </summary>
public static class ReactionLightGuidedVoices
{
    const string ResourceFolder = "Voices/ReactionLightGuided/";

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
        Map(ReactionLightGuidedDialogue.Welcome(1), "rl_g_p1_welcome");
        Map(ReactionLightGuidedDialogue.TeachPoke(1), "rl_g_p1_teach_poke");
        Map(ReactionLightGuidedDialogue.TryPokeGestureNow(1), "rl_g_p1_try_gesture");
        Map(ReactionLightGuidedDialogue.GestureGripOrTrigger, "rl_g_p1_hold_gesture");
        Map(ReactionLightGuidedDialogue.TeachStartButton, "rl_g_p1_teach_start");
        Map(ReactionLightGuidedDialogue.PressStartNow, "rl_g_p1_press_start");
        Map(ReactionLightGuidedDialogue.HandDemoWatch, "rl_g_p1_demo_watch");
        Map(ReactionLightGuidedDialogue.HandDemoGreen, "rl_g_p1_demo_green");
        Map(ReactionLightGuidedDialogue.HandDemoRedWrong, "rl_g_p1_demo_red");
        Map(ReactionLightGuidedDialogue.HandDemoDone, "rl_g_p1_demo_done");
        Map(ReactionLightGuidedDialogue.YourTurnPoke(1), "rl_g_p1_your_turn");
        Map(ReactionLightGuidedDialogue.PokeHerePrompt, "rl_g_p1_poke_here");
        Map(ReactionLightGuidedDialogue.Completion(1), "rl_g_p1_completion");
        // Phase I fail / retry
        Map(ReactionLightGuidedDialogue.MissedPhase1, "rl_g_p1_missed");
        Map(ReactionLightGuidedDialogue.WrongTarget, "rl_g_p1_wrong_target");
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
            Debug.LogWarning("[ReactionLightGuidedVoices] Missing clip: Resources/" + ResourceFolder + clipId);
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

        GameObject host = GameObject.Find("ReactionLightGuidedVoices");
        if (host == null)
        {
            host = new GameObject("ReactionLightGuidedVoices");
            if (ReactionLightGuidedLesson.Instance != null)
                host.transform.SetParent(ReactionLightGuidedLesson.Instance.transform, false);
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
