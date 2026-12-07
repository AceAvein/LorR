#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Aligns URP pipeline asset versions with the installed URP package
/// (required before Android/player builds).
/// Menu: LorR / Build / Upgrade URP Assets For Current Package
/// </summary>
public static class LorRUpgradeUrpAssets
{
    const string GlobalSettingsPath = "Assets/Settings/UniversalRenderPipelineGlobalSettings.asset";
    // URP 17.2 (Unity 6000.2) expected versions
    const int ExpectedPipelineAssetVersion = 12;
    const int ExpectedGlobalSettingsVersion = 8;

    [MenuItem("LorR/Build/Upgrade URP Assets For Current Package")]
    public static void UpgradeAll()
    {
        int fixedCount = 0;

        string[] guids = AssetDatabase.FindAssets("t:UniversalRenderPipelineAsset");
        for (int i = 0; i < guids.Length; i++)
        {
            string path = AssetDatabase.GUIDToAssetPath(guids[i]);
            UniversalRenderPipelineAsset asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null)
                continue;

            SerializedObject so = new SerializedObject(asset);
            SerializedProperty ver = so.FindProperty("k_AssetVersion");
            SerializedProperty prev = so.FindProperty("k_AssetPreviousVersion");
            if (ver != null && ver.intValue != ExpectedPipelineAssetVersion)
            {
                Debug.Log("[LorR URP] " + path + " version " + ver.intValue + " → " + ExpectedPipelineAssetVersion);
                ver.intValue = ExpectedPipelineAssetVersion;
                if (prev != null)
                    prev.intValue = ExpectedPipelineAssetVersion;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(asset);
                fixedCount++;
            }
            else
            {
                EditorUtility.SetDirty(asset);
                Debug.Log("[LorR URP] OK pipeline asset: " + path);
            }
        }

        Object global = AssetDatabase.LoadMainAssetAtPath(GlobalSettingsPath);
        if (global != null)
        {
            SerializedObject so = new SerializedObject(global);
            SerializedProperty ver = so.FindProperty("m_AssetVersion");
            if (ver != null && ver.intValue != ExpectedGlobalSettingsVersion)
            {
                Debug.Log("[LorR URP] Global Settings version " + ver.intValue + " → " + ExpectedGlobalSettingsVersion);
                ver.intValue = ExpectedGlobalSettingsVersion;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(global);
                fixedCount++;
            }
            else
                Debug.Log("[LorR URP] OK Global Settings");
        }
        else
            Debug.LogWarning("[LorR URP] Missing " + GlobalSettingsPath);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[LorR URP] Done. Fixed " + fixedCount + " asset(s). Re-try Android build.");
    }
}
#endif
