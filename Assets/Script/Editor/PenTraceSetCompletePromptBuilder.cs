#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Ensures SetCompletePrompt exists under each TracingBoard_Set* without rewriting pose.
/// Menu: LorR / Pen Trace / Sync Set Complete Prompts On All Desks
/// </summary>
public static class PenTraceSetCompletePromptBuilder
{
    public const string PromptName = PenTraceSetCompletePrompt.ObjectName;
    const string ScenePath = "Assets/Scenes/Scene Simulation/Pen Control Tracing.unity";

    static readonly string[] BoardNames =
    {
        "TracingBoard_Set1",
        "TracingBoard_Set2",
        "TracingBoard_Set3"
    };

    [MenuItem("LorR/Pen Trace/Sync Set Complete Prompts On All Desks")]
    public static void CreateOrRefresh()
    {
        Scene scene = EditorSceneManager.GetActiveScene();
        if (!scene.path.Replace('\\', '/').EndsWith("Pen Control Tracing.unity"))
            scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

        if (!scene.IsValid())
        {
            EditorUtility.DisplayDialog("Pen Trace", "Failed to open Pen Control Tracing scene.", "OK");
            return;
        }

        Transform set1 = FindNamed(BoardNames[0]);
        Transform source = set1 != null ? FindPromptUnder(set1) : null;

        int synced = 0;
        for (int i = 0; i < BoardNames.Length; i++)
        {
            Transform board = FindNamed(BoardNames[i]);
            if (board == null)
            {
                Debug.LogWarning("[PenTraceSetCompletePrompt] Missing " + BoardNames[i]);
                continue;
            }

            Transform prompt = FindPromptUnder(board);
            if (prompt == null)
            {
                GameObject go = new GameObject(PromptName);
                go.transform.SetParent(board, false);
                if (source != null)
                {
                    go.transform.localPosition = source.localPosition;
                    go.transform.localRotation = source.localRotation;
                    go.transform.localScale = source.localScale;
                    RectTransform srcRect = source as RectTransform;
                    RectTransform dstRect = go.GetComponent<RectTransform>();
                    if (srcRect != null)
                    {
                        if (dstRect == null)
                            dstRect = go.AddComponent<RectTransform>();
                        dstRect.anchorMin = srcRect.anchorMin;
                        dstRect.anchorMax = srcRect.anchorMax;
                        dstRect.pivot = srcRect.pivot;
                        dstRect.anchoredPosition = srcRect.anchoredPosition;
                        dstRect.sizeDelta = srcRect.sizeDelta;
                    }
                }

                PenTraceSetCompletePrompt marker = go.AddComponent<PenTraceSetCompletePrompt>();
                marker.PrepareForShow();
                go.SetActive(false);
                prompt = go.transform;
            }
            else
            {
                PenTraceSetCompletePrompt marker = prompt.GetComponent<PenTraceSetCompletePrompt>();
                if (marker == null)
                    marker = prompt.gameObject.AddComponent<PenTraceSetCompletePrompt>();
                marker.PrepareForShow();
                // Do not change transform — keep authored orientation.
                prompt.gameObject.SetActive(false);
            }

            EditorUtility.SetDirty(prompt.gameObject);
            synced++;
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[PenTraceSetCompletePrompt] Ensured prompts on " + synced + " desk(s). Orientation left as authored.");
    }

    public static void CreateOrRefreshBatch()
    {
        try
        {
            CreateOrRefresh();
            EditorApplication.Exit(0);
        }
        catch (System.Exception ex)
        {
            Debug.LogError(ex);
            EditorApplication.Exit(1);
        }
    }

    static Transform FindPromptUnder(Transform board)
    {
        Transform underAnchor = board.Find(PenTraceSetCompletePrompt.AnchorName + "/" + PromptName);
        if (underAnchor != null)
            return underAnchor;
        return board.Find(PromptName);
    }

    static Transform FindNamed(string objectName)
    {
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i].name == objectName)
                return transforms[i];
        }
        return null;
    }
}
#endif
