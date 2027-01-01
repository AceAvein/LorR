using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// I-12: shared correct / incorrect cue on the VR eyes.
/// A camera-locked quad fills each eye. Only the outer rim is tinted, like a damage vignette.
/// </summary>
public class SideFeedbackIndicator : MonoBehaviour
{
    const float PulseSeconds = 0.7f;
    const float HoldAlpha = 0.62f;
    const float PeakAlpha = 0.78f;
    const float MinFov = 110f;
    const float Overscan = 1.5f;

    static SideFeedbackIndicator active;

    Transform overlay;
    MeshRenderer overlayRenderer;
    Material overlayMaterial;
    Texture2D vignetteTexture;
    Color tint = Color.clear;
    float pulseUntil;
    bool holdingWrong;
    float holdAlpha;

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

        GameObject host = new GameObject("SideFeedbackIndicator");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<SideFeedbackIndicator>();
    }

    public static void ShowCorrect()
    {
        Ensure();
        if (active != null)
            active.Pulse(new Color(0.15f, 0.85f, 0.28f, 1f));
    }

    public static void ShowWrong()
    {
        Ensure();
        if (active != null)
            active.Pulse(new Color(0.92f, 0.08f, 0.08f, 1f));
    }

    public static void HoldWrong(bool on)
    {
        Ensure();
        if (active != null)
            active.holdingWrong = on;
    }

    static void Ensure()
    {
        if (active != null)
            return;

        Scene scene = SceneManager.GetActiveScene();
        TryCreate(scene);
    }

    void Awake()
    {
        if (active != null && active != this)
        {
            Destroy(gameObject);
            return;
        }

        active = this;
        BuildOverlay();
    }

    void OnDestroy()
    {
        if (active == this)
            active = null;

        if (overlay != null)
            Destroy(overlay.gameObject);
        if (overlayMaterial != null)
            Destroy(overlayMaterial);
        if (vignetteTexture != null)
            Destroy(vignetteTexture);
    }

    void LateUpdate()
    {
        AttachToHeadset();

        if (GamePauseMenu.IsFrozen)
        {
            SetAlpha(0f);
            return;
        }

        float alpha = 0f;
        if (holdingWrong)
        {
            holdAlpha = Mathf.MoveTowards(holdAlpha, HoldAlpha, Time.unscaledDeltaTime * 4f);
            alpha = holdAlpha;
            tint = new Color(0.92f, 0.08f, 0.08f, 1f);
        }
        else
        {
            holdAlpha = Mathf.MoveTowards(holdAlpha, 0f, Time.unscaledDeltaTime * 3f);
            if (Time.unscaledTime < pulseUntil)
            {
                float t = 1f - ((pulseUntil - Time.unscaledTime) / PulseSeconds);
                alpha = t < 0.25f ? Mathf.Lerp(0f, PeakAlpha, t / 0.25f) : Mathf.Lerp(PeakAlpha, 0f, (t - 0.25f) / 0.75f);
            }
            else
            {
                alpha = holdAlpha;
            }
        }

        SetAlpha(alpha);
    }

    void Pulse(Color color)
    {
        tint = color;
        pulseUntil = Time.unscaledTime + PulseSeconds;
        holdingWrong = false;
    }

    void BuildOverlay()
    {
        vignetteTexture = BuildVignetteTexture(256);

        Shader shader = Shader.Find("UI/Default");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");
        if (shader == null)
            shader = Shader.Find("Unlit/Transparent");

        overlayMaterial = new Material(shader);
        overlayMaterial.name = "SideFeedbackVignette";
        overlayMaterial.mainTexture = vignetteTexture;
        overlayMaterial.color = Color.clear;
        overlayMaterial.renderQueue = 5000;
        overlayMaterial.SetInt("_ZWrite", 0);
        overlayMaterial.SetInt("_ZTest", (int)CompareFunction.Always);

        GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
        quad.name = "SideFeedbackEyeVignette";
        Collider quadCollider = quad.GetComponent<Collider>();
        if (quadCollider != null)
            Destroy(quadCollider);

        overlay = quad.transform;
        overlayRenderer = quad.GetComponent<MeshRenderer>();
        overlayRenderer.sharedMaterial = overlayMaterial;
        overlayRenderer.shadowCastingMode = ShadowCastingMode.Off;
        overlayRenderer.receiveShadows = false;
        overlayRenderer.lightProbeUsage = LightProbeUsage.Off;
        overlayRenderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        overlayRenderer.allowOcclusionWhenDynamic = false;

        AttachToHeadset();
        SetAlpha(0f);
    }

    static Texture2D BuildVignetteTexture(int size)
    {
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.filterMode = FilterMode.Bilinear;
        texture.name = "SideFeedbackVignette";

        float max = size - 1;
        for (int y = 0; y < size; y++)
        {
            float ny = (y / max) * 2f - 1f;
            for (int x = 0; x < size; x++)
            {
                float nx = (x / max) * 2f - 1f;
                float d = Mathf.Sqrt(nx * nx + ny * ny);
                // Keep the middle of each eye clear. Tint only the outer rim.
                float a = Mathf.SmoothStep(0.62f, 1.08f, d);
                a = Mathf.Pow(Mathf.Clamp01(a), 1.35f);
                texture.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }

        texture.Apply(false, false);
        return texture;
    }

    void AttachToHeadset()
    {
        Camera headset = ResolveHeadsetCamera();
        if (headset == null || overlay == null)
            return;

        if (overlay.parent != headset.transform)
            overlay.SetParent(headset.transform, false);

        float distance = Mathf.Max(headset.nearClipPlane + 0.03f, 0.08f);
        float fov = Mathf.Max(headset.fieldOfView, MinFov);
        float aspect = headset.aspect > 0.2f ? headset.aspect : 1f;
        float height = 2f * distance * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * Overscan;
        float width = height * aspect;

        overlay.localPosition = new Vector3(0f, 0f, distance);
        // Quad faces +Z; rotate so the VR camera sees the front face.
        overlay.localRotation = Quaternion.Euler(0f, 180f, 0f);
        overlay.localScale = new Vector3(width, height, 1f);
    }

    static Camera ResolveHeadsetCamera()
    {
        XROrigin origin = Object.FindFirstObjectByType<XROrigin>();
        if (origin != null && origin.Camera != null)
            return origin.Camera;
        return Camera.main;
    }

    void SetAlpha(float alpha)
    {
        if (overlayMaterial == null || overlayRenderer == null)
            return;

        Color color = tint;
        color.a = Mathf.Clamp01(alpha);
        overlayMaterial.color = color;
        overlayRenderer.enabled = color.a > 0.01f;
    }
}
