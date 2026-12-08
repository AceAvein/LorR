#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Bakes TodayScheduleNotif into Menu hierarchy so it can be edited in the Scene view.
/// Menu: LorR / Today Schedule Notif / Build Into Menu Scene
/// </summary>
public static class TodayScheduleNotifSceneBuilder
{
    const string MenuScenePath = "Assets/Scenes/Menu.unity";

    [MenuItem("LorR/Today Schedule Notif/Build Into Menu Scene")]
    public static void CreateOrRefresh()
    {
        Scene scene = EditorSceneManager.OpenScene(MenuScenePath, OpenSceneMode.Single);
        if (!scene.IsValid())
        {
            EditorUtility.DisplayDialog("Today Schedule Notif", "Failed to open Menu scene.", "OK");
            return;
        }

        TodayScheduleNotifUI ui = EnsurePanel(scene);
        EditorUtility.SetDirty(ui);
        EditorUtility.SetDirty(ui.gameObject);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);

        Selection.activeGameObject = ui.gameObject;
        EditorGUIUtility.PingObject(ui.gameObject);
        Debug.Log("[TodayScheduleNotif] Built into Menu hierarchy: " + TodayScheduleNotifUI.RootName +
                  " (Panel left active for design edits; runtime hides it).");
    }

    /// <summary>Batchmode entry: Unity -executeMethod TodayScheduleNotifSceneBuilder.BuildBatch</summary>
    public static void BuildBatch()
    {
        CreateOrRefresh();
        EditorApplication.Exit(0);
    }

    static TodayScheduleNotifUI EnsurePanel(Scene scene)
    {
        TodayScheduleNotifUI existing = UnityEngine.Object.FindFirstObjectByType<TodayScheduleNotifUI>(FindObjectsInactive.Include);
        GameObject root;
        if (existing != null)
            root = existing.gameObject;
        else
        {
            root = new GameObject(TodayScheduleNotifUI.RootName);
            SceneManager.MoveGameObjectToScene(root, scene);
        }

        root.name = TodayScheduleNotifUI.RootName;
        root.SetActive(true);

        TodayScheduleNotifUI.ConfigureWorldCanvas(root);

        TodayScheduleNotifUI ui = root.GetComponent<TodayScheduleNotifUI>();
        if (ui == null)
            ui = root.AddComponent<TodayScheduleNotifUI>();

        EnsureTrackedDeviceRaycaster(root);
        ui.BuildHierarchy();

        // Active in Hierarchy so the designer can tweak Card / texts / buttons.
        root.SetActive(true);
        Transform panel = root.transform.Find("Panel");
        if (panel != null)
            panel.gameObject.SetActive(true);

        return ui;
    }

    static void EnsureTrackedDeviceRaycaster(GameObject root)
    {
        System.Type type = System.Type.GetType(
            "UnityEngine.XR.Interaction.Toolkit.UI.TrackedDeviceGraphicRaycaster, Unity.XR.Interaction.Toolkit");
        if (type == null)
            return;
        if (root.GetComponent(type) == null)
            root.AddComponent(type);
    }
}
#endif

