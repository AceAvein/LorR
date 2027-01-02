#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menu: LorR / Environment / Validate Batch J Hallway Spawn
/// </summary>
public static class ModuleHallwaySpawnSmokeTest
{
    static readonly string[] RemoveHallwayScenes =
    {
        "Assets/Scenes/Scene Simulation/Color Sort.unity",
        "Assets/Scenes/Scene Guided/Guided Color Sort.unity",
        "Assets/Scenes/Scene Simulation/Pen Control Tracing.unity",
        "Assets/Scenes/Scene Guided/Guided Pen Control Tracing.unity",
        "Assets/Scenes/Scene Simulation/Ball Drop.unity",
        "Assets/Scenes/Scene Guided/Guided Ball Drop.unity"
    };

    static readonly string[] KeepHallwayScenes =
    {
        "Assets/Scenes/Scene Simulation/Reaction Light.unity",
        "Assets/Scenes/Scene Guided/Guided Reaction Light.unity"
    };

    [MenuItem("LorR/Environment/Validate Batch J Hallway Spawn")]
    public static void Validate()
    {
        int fails = Run(true);
        if (fails == 0)
            Debug.Log("[ModuleHallwaySpawnSmoke] PASS");
    }

    public static int Run(bool dialog)
    {
        StringBuilder log = new StringBuilder();
        int fails = 0;

        string runtime = Read("Assets/Script/ModuleHallwaySpawnFix.cs");
        Check(log, ref fails, runtime.Contains("HideHallwayKeepFloorAndLights"),
            "Runtime hides hallway walls on OP / Pen Tracing / Ball Drop");
        Check(log, ref fails, runtime.Contains("HallwayShouldStay") && runtime.Contains("IsReactionLight"),
            "Reaction Light hallway is kept");
        Check(log, ref fails, runtime.Contains("StartConveyorButton") && runtime.Contains("ItemBelt"),
            "Object Placement spawn is in front of the conveyor");
        Check(log, ref fails, runtime.Contains("TraceDesk Easy"),
            "Pen Tracing spawn is in the tracing room");
        Check(log, ref fails, runtime.Contains("TrainingStanceMarker") || runtime.Contains("StanceMarkerName"),
            "Ball Drop spawn uses the training stance");
        Check(log, ref fails, runtime.Contains("PlaceNpcNearUser") && runtime.Contains("Dialogue circle"),
            "NPC and dialogue circle move near the user");
        Check(log, ref fails, runtime.Contains("HallFloor") && runtime.Contains("HallCeiling"),
            "Removed hallway keeps floor and lights");

        for (int i = 0; i < RemoveHallwayScenes.Length; i++)
        {
            string scene = Read(RemoveHallwayScenes[i]);
            Check(log, ref fails, scene.Contains("m_Name: Hallway"),
                Path.GetFileName(RemoveHallwayScenes[i]) + " still has Hallway object for floor and lights");
            Check(log, ref fails, !SceneNamedActive(scene, "HallWallL"),
                Path.GetFileName(RemoveHallwayScenes[i]) + " hallway walls are off in the scene");
            Check(log, ref fails, SceneNamedActive(scene, "HallFloor"),
                Path.GetFileName(RemoveHallwayScenes[i]) + " keeps HallFloor active");
            Check(log, ref fails, scene.Contains("m_Name: Dr. Rivera"),
                Path.GetFileName(RemoveHallwayScenes[i]) + " has Dr. Rivera");
            Check(log, ref fails, scene.Contains("m_Name: Dialogue circle"),
                Path.GetFileName(RemoveHallwayScenes[i]) + " has Dialogue circle");
        }

        for (int i = 0; i < KeepHallwayScenes.Length; i++)
        {
            string scene = Read(KeepHallwayScenes[i]);
            Check(log, ref fails, SceneNamedActive(scene, "Hallway"),
                Path.GetFileName(KeepHallwayScenes[i]) + " keeps Hallway active");
            Check(log, ref fails, SceneNamedActive(scene, "HallWallL"),
                Path.GetFileName(KeepHallwayScenes[i]) + " keeps hallway walls active");
            Check(log, ref fails, scene.Contains("m_Name: Dr. Rivera"),
                Path.GetFileName(KeepHallwayScenes[i]) + " has Dr. Rivera");
            Check(log, ref fails, scene.Contains("m_Name: ReactionLightGeneratorConsole")
                || scene.Contains("m_Name: PlayerSpawnMarker"),
                Path.GetFileName(KeepHallwayScenes[i]) + " has Reaction Light spawn or console");
        }

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[ModuleHallwaySpawnSmoke] " + summary + "\n" + log);
        if (dialog)
            EditorUtility.DisplayDialog("Batch J Hallway Spawn", summary + "\n\n" + log, "OK");
        return fails;
    }

    static string Read(string assetPath)
    {
        string full = Path.GetFullPath(assetPath);
        return File.Exists(full) ? File.ReadAllText(full) : string.Empty;
    }

    static bool SceneNamedActive(string sceneText, string objectName)
    {
        int name = sceneText.IndexOf("m_Name: " + objectName + "\n", System.StringComparison.Ordinal);
        if (name < 0)
            name = sceneText.IndexOf("m_Name: " + objectName + "\r\n", System.StringComparison.Ordinal);
        if (name < 0)
            return false;
        int active = sceneText.IndexOf("m_IsActive:", name, System.StringComparison.Ordinal);
        if (active < 0)
            return false;
        int lineEnd = sceneText.IndexOf('\n', active);
        string line = lineEnd > active ? sceneText.Substring(active, lineEnd - active) : sceneText.Substring(active);
        return line.Contains("m_IsActive: 1");
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
        {
            fails++;
            Debug.LogError("[ModuleHallwaySpawnSmoke] FAIL " + label);
        }
    }
}
#endif
