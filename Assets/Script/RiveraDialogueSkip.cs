using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

/// <summary>
/// I-06: Skip on every Dr. Rivera Talk box, Guided and Unguided, all 4 modules.
/// Skip finishes the current NPC line. It does not skip the training step.
/// </summary>
public static class RiveraDialogueSkip
{
    public const string ButtonName = "SkipDialogue";

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        EnsureAllTalkBoxes();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        EnsureAllTalkBoxes();
    }

    public static void EnsureForTalk(TMP_Text talkText)
    {
        if (talkText == null)
            return;

        Transform talk = talkText.transform;
        while (talk != null && talk.name != "Talk")
            talk = talk.parent;
        if (talk == null)
            talk = talkText.transform;

        EnsureOnTalk(talk);
    }

    public static void EnsureAllTalkBoxes()
    {
        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && all[i].name == "Talk")
                EnsureOnTalk(all[i]);
        }
    }

    public static TMP_Text FindTalkText(Transform talk)
    {
        if (talk == null)
            return null;

        TMP_Text[] texts = talk.GetComponentsInChildren<TMP_Text>(true);
        for (int i = 0; i < texts.Length; i++)
        {
            if (texts[i] != null && !IsUnderSkip(texts[i].transform))
                return texts[i];
        }

        return null;
    }

    static bool IsUnderSkip(Transform t)
    {
        while (t != null)
        {
            if (t.name == ButtonName)
                return true;
            t = t.parent;
        }

        return false;
    }

    static Transform FindPlate(Transform talk)
    {
        if (talk == null)
            return null;

        Transform named = talk.Find("Image");
        if (named != null)
            return named;

        for (int i = 0; i < talk.childCount; i++)
        {
            Transform child = talk.GetChild(i);
            if (child != null && child.name == "Image")
                return child;
        }

        return talk;
    }

    static void EnsureOnTalk(Transform talk)
    {
        if (talk == null)
            return;

        Canvas canvas = talk.GetComponent<Canvas>();
        if (canvas != null && canvas.worldCamera == null && Camera.main != null)
            canvas.worldCamera = Camera.main;

        if (talk.GetComponent<GraphicRaycaster>() == null)
            talk.gameObject.AddComponent<GraphicRaycaster>();
        if (talk.GetComponent<TrackedDeviceGraphicRaycaster>() == null)
            talk.gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();

        Transform plate = FindPlate(talk);
        Transform existing = plate.Find(ButtonName);
        if (existing == null)
            existing = talk.Find(ButtonName);

        GameObject go;
        if (existing != null)
            go = existing.gameObject;
        else
            go = new GameObject(ButtonName, typeof(RectTransform), typeof(Image), typeof(Button));

        go.transform.SetParent(plate, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.62f, -0.28f);
        rt.anchorMax = new Vector2(1.00f, -0.04f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.localScale = Vector3.one;
        rt.localRotation = Quaternion.identity;
        go.transform.SetAsLastSibling();

        Image image = go.GetComponent<Image>();
        if (image == null)
            image = go.AddComponent<Image>();
        image.color = new Color(0.12f, 0.40f, 0.42f, 1f);
        image.raycastTarget = true;

        Button button = go.GetComponent<Button>();
        if (button == null)
            button = go.AddComponent<Button>();
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(RiveraDialoguePager.RequestSkip);

        Transform labelT = go.transform.Find("Label");
        GameObject labelGo;
        if (labelT != null)
            labelGo = labelT.gameObject;
        else
            labelGo = new GameObject("Label", typeof(RectTransform));
        labelGo.transform.SetParent(go.transform, false);

        TextMeshProUGUI label = labelGo.GetComponent<TextMeshProUGUI>();
        if (label == null)
            label = labelGo.AddComponent<TextMeshProUGUI>();
        label.text = "Skip";
        label.fontSize = 0.32f;
        label.alignment = TextAlignmentOptions.Center;
        label.color = Color.white;
        label.fontStyle = FontStyles.Bold;
        label.raycastTarget = false;
        label.textWrappingMode = TextWrappingModes.NoWrap;

        TMP_Text sample = FindTalkText(talk);
        if (sample != null && sample.font != null)
            label.font = sample.font;

        RectTransform labelRt = label.rectTransform;
        labelRt.anchorMin = Vector2.zero;
        labelRt.anchorMax = Vector2.one;
        labelRt.offsetMin = Vector2.zero;
        labelRt.offsetMax = Vector2.zero;
    }
}
