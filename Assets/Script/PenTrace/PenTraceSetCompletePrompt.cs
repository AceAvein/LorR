using TMPro;
using UnityEngine;

/// <summary>
/// Scene-authored "Set Complete — Move to next table" under TracingBoard_Set*.
/// Hierarchy pose/scale/orientation is owned by you — runtime never rewrites transform.
/// </summary>
[DisallowMultipleComponent]
public class PenTraceSetCompletePrompt : MonoBehaviour
{
    public const string ObjectName = "SetCompletePrompt";
    public const string AnchorName = "SetCompletePromptAnchor";
    public const string DefaultMessage = "Set Complete — Move to next table";

    [TextArea]
    public string message = DefaultMessage;

    /// <summary>Only sets the string. Does not move/rotate/scale this object.</summary>
    public void PrepareForShow()
    {
        if (gameObject.name != ObjectName)
            gameObject.name = ObjectName;

        message = DefaultMessage;

        TextMeshPro tmp = GetComponent<TextMeshPro>();
        if (tmp == null)
            tmp = gameObject.AddComponent<TextMeshPro>();

        tmp.text = DefaultMessage;
        tmp.raycastTarget = false;

        Renderer textRenderer = tmp.renderer;
        if (textRenderer != null)
            textRenderer.sortingOrder = 40;
    }
}
