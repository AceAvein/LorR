using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Batch N: hide the basketball hoop, mark the live drop points, and keep
/// Ball Drop instructional text on the objective screen.
/// Does not change spawn positions, fall speeds, or phase rules.
/// </summary>
public class BallDropSpaceFix : MonoBehaviour
{
    public const string ObjectiveBody =
        "LOOK UP AT THE DROP POINTS ABOVE YOU. CATCH EACH FALLING BALL WITH YOUR NON-DOMINANT HAND.";

    public const string ObjectiveText = "OBJECTIVE:\n\n" + ObjectiveBody;

    const float CueWorldSize = 0.16f;
    const float DropLineLength = 0.28f;
    static readonly Color CueColor = new Color(0.15f, 0.85f, 1f, 1f);

    static BallDropSpaceFix active;
    static Material cueMaterial;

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
        if (!scene.IsValid() || !ModuleScenes.IsBallDrop(scene.name))
            return;
        if (active != null)
            return;

        GameObject host = new GameObject("BallDropSpaceFix");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<BallDropSpaceFix>();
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
        HideHoop();
        MarkDropPoints();
        ApplyObjectiveText();
    }

    public static void HideHoop()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t.name != "Hoop")
                continue;
            if (t.gameObject.activeSelf)
                t.gameObject.SetActive(false);
        }
    }

    public static void MarkDropPoints()
    {
        List<Transform> points = CollectSpawnPoints();
        for (int i = 0; i < points.Count; i++)
            EnsureCue(points[i]);
    }

    public static void ApplyObjectiveText()
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] == null || all[i].name != "Text_Objective")
                continue;

            TMP_Text label = all[i].GetComponent<TMP_Text>();
            if (label == null)
                continue;

            label.text = ObjectiveText;
            label.textWrappingMode = TextWrappingModes.Normal;
        }
    }

    static List<Transform> CollectSpawnPoints()
    {
        List<Transform> found = new List<Transform>();
        BallDropSystem system = FindFirstObjectByType<BallDropSystem>(FindObjectsInactive.Include);
        Transform root = system != null ? system.transformAbove : null;
        if (root == null)
        {
            GameObject hangers = GameObject.Find("Hangers");
            if (hangers != null)
                root = hangers.transform;
        }

        if (root == null)
            return found;

        for (int i = 0; i < root.childCount; i++)
        {
            Transform child = root.GetChild(i);
            if (child == null)
                continue;

            Transform spawn = FindSpawnPoint(child);
            if (spawn != null && !found.Contains(spawn))
                found.Add(spawn);
        }

        return found;
    }

    static Transform FindSpawnPoint(Transform hanger)
    {
        if (hanger.name == "SpawnPoint" || hanger.name.StartsWith("SpawnPoint"))
            return hanger;

        for (int i = 0; i < hanger.childCount; i++)
        {
            Transform child = hanger.GetChild(i);
            if (child != null && (child.name == "SpawnPoint" || child.name.StartsWith("SpawnPoint")))
                return child;
        }

        return hanger.childCount > 0 ? hanger.GetChild(0) : hanger;
    }

    static void EnsureCue(Transform spawn)
    {
        if (spawn == null)
            return;

        BrightenExistingMarker(spawn);

        Transform existing = spawn.Find("DropCue");
        GameObject cue = existing != null ? existing.gameObject : new GameObject("DropCue");
        cue.transform.SetParent(spawn, false);
        cue.transform.localPosition = Vector3.zero;
        cue.transform.localRotation = Quaternion.identity;
        cue.transform.localScale = InverseLossy(spawn, CueWorldSize);

        Transform ball = cue.transform.Find("DropCueBall");
        if (ball == null)
        {
            GameObject sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "DropCueBall";
            sphere.transform.SetParent(cue.transform, false);
            sphere.transform.localPosition = Vector3.zero;
            sphere.transform.localRotation = Quaternion.identity;
            sphere.transform.localScale = Vector3.one;
            DestroyCollider(sphere);
            ApplyCueMaterial(sphere);
        }

        Transform line = cue.transform.Find("DropCueLine");
        if (line == null)
        {
            GameObject column = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            column.name = "DropCueLine";
            column.transform.SetParent(cue.transform, false);
            DestroyCollider(column);
            ApplyCueMaterial(column);
        }

        Transform lineT = cue.transform.Find("DropCueLine");
        if (lineT != null)
        {
            float worldScale = Mathf.Max(0.0001f, CueWorldSize);
            lineT.localRotation = Quaternion.identity;
            lineT.localScale = new Vector3(0.18f, DropLineLength / (2f * worldScale), 0.18f);
            lineT.localPosition = new Vector3(0f, -DropLineLength / (2f * worldScale), 0f);
        }
    }

    static void BrightenExistingMarker(Transform spawn)
    {
        for (int i = 0; i < spawn.childCount; i++)
        {
            Transform child = spawn.GetChild(i);
            if (child == null || child.name != "marker")
                continue;

            Renderer renderer = child.GetComponent<Renderer>();
            if (renderer != null)
                renderer.sharedMaterial = CueMaterial();
        }
    }

    static Vector3 InverseLossy(Transform spawn, float worldSize)
    {
        Vector3 lossy = spawn.lossyScale;
        return new Vector3(
            worldSize / Mathf.Max(0.0001f, Mathf.Abs(lossy.x)),
            worldSize / Mathf.Max(0.0001f, Mathf.Abs(lossy.y)),
            worldSize / Mathf.Max(0.0001f, Mathf.Abs(lossy.z)));
    }

    static void ApplyCueMaterial(GameObject go)
    {
        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null)
            renderer.sharedMaterial = CueMaterial();
    }

    static Material CueMaterial()
    {
        if (cueMaterial != null)
            return cueMaterial;

        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        cueMaterial = new Material(shader);
        cueMaterial.name = "BD_DropCue";
        if (cueMaterial.HasProperty("_BaseColor"))
            cueMaterial.SetColor("_BaseColor", CueColor);
        if (cueMaterial.HasProperty("_Color"))
            cueMaterial.SetColor("_Color", CueColor);
        if (cueMaterial.HasProperty("_EmissionColor"))
        {
            cueMaterial.EnableKeyword("_EMISSION");
            cueMaterial.SetColor("_EmissionColor", CueColor * 0.65f);
        }

        return cueMaterial;
    }

    static void DestroyCollider(GameObject go)
    {
        Collider collider = go.GetComponent<Collider>();
        if (collider != null)
            Destroy(collider);
    }
}
