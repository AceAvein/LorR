using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// I-14: keep objective/Start panels on the Color Sort headset pose and size.
/// </summary>
public class ObjectiveScreenFit : MonoBehaviour
{
    public const float Distance = 1.796f;
    public const float Scale = 0.00877041f;
    public static readonly Vector2 AnchoredPosition = new Vector2(-0.126f, 0.074595f);
    public static readonly Vector2 SizeDelta = new Vector2(100f, 100f);

    static ObjectiveScreenFit active;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreate(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryCreate(scene);
    }

    static void TryCreate(Scene scene)
    {
        if (!scene.IsValid() || !ModuleScenes.IsPlayModule(scene.name))
            return;

        if (active != null)
            return;

        GameObject host = new GameObject("ObjectiveScreenFit");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ObjectiveScreenFit>();
    }

    void Awake()
    {
        if (active != null && active != this)
        {
            Destroy(gameObject);
            return;
        }

        active = this;
        Apply();
    }

    void Start()
    {
        Apply();
    }

    void OnDestroy()
    {
        if (active == this)
            active = null;
    }

    public static void Apply()
    {
        GameObject screen = FindObjectiveScreen();
        if (screen == null)
            return;

        Camera headset = Camera.main;
        if (headset != null && screen.transform.parent != headset.transform)
            screen.transform.SetParent(headset.transform, false);

        screen.transform.localPosition = new Vector3(0f, 0f, Distance);
        screen.transform.localRotation = Quaternion.identity;
        screen.transform.localScale = new Vector3(Scale, Scale, Scale);

        RectTransform rect = screen.transform as RectTransform;
        if (rect != null)
        {
            rect.anchorMin = new Vector2(0.5f, 0.5f);
            rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = AnchoredPosition;
            rect.sizeDelta = SizeDelta;
        }
    }

    static GameObject FindObjectiveScreen()
    {
        Transform[] transforms = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < transforms.Length; i++)
        {
            if (transforms[i] != null && transforms[i].name == "ObjectiveScreen")
                return transforms[i].gameObject;
        }

        return null;
    }
}
