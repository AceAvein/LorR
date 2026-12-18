#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>
/// Softens Editor hangs on "Executing OnBeforeAssemblyReload Callbacks"
/// when scripts recompile during Play (OpenXR / Firebase / DontDestroyOnLoad).
/// </summary>
[InitializeOnLoad]
public static class LorRAssemblyReloadSafety
{
    static LorRAssemblyReloadSafety()
    {
        AssemblyReloadEvents.beforeAssemblyReload -= OnBeforeAssemblyReload;
        AssemblyReloadEvents.beforeAssemblyReload += OnBeforeAssemblyReload;
        EditorApplication.playModeStateChanged -= OnPlayModeChanged;
        EditorApplication.playModeStateChanged += OnPlayModeChanged;
    }

    static void OnPlayModeChanged(PlayModeStateChange state)
    {
        if (state != PlayModeStateChange.ExitingPlayMode)
            return;
        SoftStopExternalServices("ExitingPlayMode");
    }

    static void OnBeforeAssemblyReload()
    {
        SoftStopExternalServices("BeforeAssemblyReload");
        ReactionLightIntroDirector.GuidedDemoBootstrap = false;
    }

    static void SoftStopExternalServices(string reason)
    {
        try
        {
            FirebaseProfileSync.StopSync();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[LorRAssemblyReloadSafety] Firebase stop failed (" + reason + "): " + ex.Message);
        }

        try
        {
            FirebaseBootstrap bootstrap = Object.FindFirstObjectByType<FirebaseBootstrap>();
            if (bootstrap != null)
                bootstrap.ClearMainThreadQueue();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[LorRAssemblyReloadSafety] Queue clear failed (" + reason + "): " + ex.Message);
        }
    }
}
#endif
