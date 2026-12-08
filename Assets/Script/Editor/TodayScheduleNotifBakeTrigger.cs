#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Polls for Temp/bake_today_schedule_notif.flag and bakes TodayScheduleNotif into Menu
/// while the editor is already open (batchmode cannot attach to an open project).
/// </summary>
[InitializeOnLoad]
public static class TodayScheduleNotifBakeTrigger
{
    const string FlagPath = "Temp/bake_today_schedule_notif.flag";
    static double nextCheck;

    static TodayScheduleNotifBakeTrigger()
    {
        EditorApplication.update += Poll;
        nextCheck = EditorApplication.timeSinceStartup + 1.0;
    }

    static void Poll()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
            return;
        if (EditorApplication.timeSinceStartup < nextCheck)
            return;

        nextCheck = EditorApplication.timeSinceStartup + 1.5;

        string abs = Path.GetFullPath(Path.Combine(Application.dataPath, "..", FlagPath));
        if (!File.Exists(abs))
            return;

        try { File.Delete(abs); }
        catch { return; }

        Debug.Log("[TodayScheduleNotif] Flag detected — baking into Menu scene…");
        try
        {
            TodayScheduleNotifSceneBuilder.CreateOrRefresh();
        }
        catch (System.Exception ex)
        {
            Debug.LogError("[TodayScheduleNotif] Bake failed: " + ex);
        }
    }
}
#endif
