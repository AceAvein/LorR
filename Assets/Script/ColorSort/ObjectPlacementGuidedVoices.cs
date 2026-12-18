using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Guided Object Placement VO — Resources/Voices/ObjectPlacementGuided/{id}.mp3
/// Phase I clips; lookup by exact dialogue line.
/// </summary>
public static class ObjectPlacementGuidedVoices
{
    const string ResourceFolder = "Voices/ObjectPlacementGuided/";

    static readonly Dictionary<string, string> LineToClipId = new Dictionary<string, string>();
    static readonly Dictionary<string, AudioClip> ClipCache = new Dictionary<string, AudioClip>();
    static AudioSource speaker;
    static bool mapBuilt;

    static void EnsureMap()
    {
        if (mapBuilt)
            return;
        mapBuilt = true;

        Map(ObjectPlacementGuidedDialogue.Welcome(1), "01_Welcome");
        Map(ObjectPlacementGuidedDialogue.TeachControls, "02_TeachControls");
        Map(ObjectPlacementGuidedDialogue.TryGestureGripNow, "03_TryGestureGrip");
        Map(ObjectPlacementGuidedDialogue.GestureHoldGrip, "04_HoldGrip");
        Map(ObjectPlacementGuidedDialogue.TryGestureTriggerNow, "05_TryGestureTrigger");
        Map(ObjectPlacementGuidedDialogue.GestureHoldTrigger, "06_HoldTrigger");
        Map(ObjectPlacementGuidedDialogue.TeachStartButton, "07_TeachStart");
        Map(ObjectPlacementGuidedDialogue.PressStartNow, "08_PressStart");
        Map(ObjectPlacementGuidedDialogue.HandDemoWatch, "09_DemoWatch");
        Map(ObjectPlacementGuidedDialogue.HandDemoBoxes, "10_DemoBoxes");
        Map(ObjectPlacementGuidedDialogue.HandDemoDone, "11_DemoDone");
        Map(ObjectPlacementGuidedDialogue.YourTurnYellow, "12_YourTurnYellow");
        Map(ObjectPlacementGuidedDialogue.NicePlace, "13_NicePlace");
        Map(ObjectPlacementGuidedDialogue.YourTurnRed, "14_YourTurnRed");
        Map(ObjectPlacementGuidedDialogue.YourTurnBoxes, "15_YourTurnBoxes");
        Map(ObjectPlacementGuidedDialogue.Completion(1), "16_Completion");

        Map(ObjectPlacementGuidedDialogue.WrongBox("yellow"), "R01_WrongBoxYellow");
        Map(ObjectPlacementGuidedDialogue.WrongBox("red"), "R02_WrongBoxGeneric");
        Map(ObjectPlacementGuidedDialogue.WrongBox(""), "R02_WrongBoxGeneric");
        Map(ObjectPlacementGuidedDialogue.PlaceHerePrompt, "R03_PlaceHere");
        Map(ObjectPlacementGuidedDialogue.WrongInput, "R04_WrongInput");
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
            Debug.LogWarning("[ObjectPlacementGuidedVoices] Missing clip: Resources/" + ResourceFolder + clipId);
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

    public static void PlayLine(string line)
    {
        Play(ClipForLine(line));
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

        GameObject host = GameObject.Find("ObjectPlacementGuidedVoices");
        if (host == null)
        {
            host = new GameObject("ObjectPlacementGuidedVoices");
            if (ObjectPlacementGuidedLesson.Instance != null)
                host.transform.SetParent(ObjectPlacementGuidedLesson.Instance.transform, false);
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
