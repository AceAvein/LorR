#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Places a movable Trash Bin in Color Sort scenes without overwriting a pose the user already set.
/// </summary>
[InitializeOnLoad]
public static class ObjectPlacementTrashBinEditor
{
    const string PrefabPath = "Assets/Scenes/Scene Simulation/Object Placement/Prefabs/TrashBin.prefab";

    static ObjectPlacementTrashBinEditor()
    {
        EditorApplication.delayCall += EnsureOpenScenes;
    }

    [MenuItem("LorR/Object Placement/Place Trash Bin")]
    public static void PlaceFromMenu()
    {
        EnsurePrefab();
        Scene scene = SceneManager.GetActiveScene();
        Transform bin = PlaceInScene(scene, true);
        if (bin != null)
        {
            Selection.activeTransform = bin;
            EditorGUIUtility.PingObject(bin.gameObject);
        }
    }

    static void EnsureOpenScenes()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;

        EnsurePrefab();

        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            Scene scene = SceneManager.GetSceneAt(i);
            if (!scene.IsValid() || !scene.isLoaded)
                continue;
            if (!ModuleScenes.IsColorSort(scene.name))
                continue;
            PlaceInScene(scene, false);
        }
    }

    static Transform PlaceInScene(Scene scene, bool selectCreated)
    {
        if (!scene.IsValid() || !ModuleScenes.IsColorSort(scene.name))
            return ObjectPlacementTrashBin.FindExisting();

        GameObject[] roots = scene.GetRootGameObjects();
        for (int i = 0; i < roots.Length; i++)
        {
            Transform found = FindNamed(roots[i].transform, ObjectPlacementTrashBinFactory.ObjectName);
            if (found == null)
                found = FindNamed(roots[i].transform, "Catch Box");
            if (found == null)
                continue;

            ObjectPlacementTrashBin existing = found.GetComponent<ObjectPlacementTrashBin>();
            if (existing == null)
                existing = found.gameObject.AddComponent<ObjectPlacementTrashBin>();
            existing.EnsureBuilt();
            return found;
        }

        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        GameObject created;
        if (prefab != null)
            created = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
        else
            created = ObjectPlacementTrashBinFactory.Create();

        if (created.scene != scene)
            SceneManager.MoveGameObjectToScene(created, scene);

        created.name = ObjectPlacementTrashBinFactory.ObjectName;
        created.transform.SetPositionAndRotation(
            ObjectPlacementTrashBinFactory.DefaultWorldPosition(),
            Quaternion.identity);

        ObjectPlacementTrashBin bin = created.GetComponent<ObjectPlacementTrashBin>();
        if (bin == null)
            bin = created.AddComponent<ObjectPlacementTrashBin>();
        bin.EnsureBuilt();

        EditorSceneManager.MarkSceneDirty(scene);
        if (selectCreated)
            Selection.activeGameObject = created;
        return created.transform;
    }

    static void EnsurePrefab()
    {
        GameObject existing = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
        if (existing != null)
        {
            ObjectPlacementTrashBin bin = existing.GetComponent<ObjectPlacementTrashBin>();
            if (bin != null)
                return;
        }

        string folder = "Assets/Scenes/Scene Simulation/Object Placement/Prefabs";
        if (!AssetDatabase.IsValidFolder(folder))
            return;

        GameObject temp = ObjectPlacementTrashBinFactory.Create();
        PrefabUtility.SaveAsPrefabAsset(temp, PrefabPath);
        Object.DestroyImmediate(temp);
        AssetDatabase.SaveAssets();
    }

    static Transform FindNamed(Transform root, string name)
    {
        if (root == null)
            return null;
        if (root.name == name)
            return root;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform found = FindNamed(root.GetChild(i), name);
            if (found != null)
                return found;
        }

        return null;
    }
}
#endif
