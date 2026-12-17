using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Menu boot gate: sync clinic data before gameplay UI feels interactive.
/// Online — wait briefly for Firebase user pull + warm schedule cache.
/// Offline / timeout — continue with local PlayerPrefs (downloaded data).
/// </summary>
public static class ClinicDataPreload
{
    public static bool Ready { get; private set; }
    public static bool UsedOfflineFallback { get; private set; }
    public static event Action OnReady;

    const float FirebaseReadyTimeoutSec = 5f;
    const float CloudPullTimeoutOnlineSec = 8f;
    const float CloudPullTimeoutOfflineSec = 0.35f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Init()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryStart(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryStart(scene);
    }

    static void TryStart(Scene scene)
    {
        if (!scene.IsValid() || scene.name != "Menu")
            return;

        Ready = false;
        UsedOfflineFallback = false;

        ClinicDataPreloadRunner runner = UnityEngine.Object.FindFirstObjectByType<ClinicDataPreloadRunner>();
        if (runner == null)
        {
            GameObject go = new GameObject("ClinicDataPreload");
            UnityEngine.Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<ClinicDataPreloadRunner>();
        }

        runner.Begin();
    }

    public static void MarkReady(bool offlineFallback)
    {
        UsedOfflineFallback = offlineFallback;
        if (Ready)
            return;

        Ready = true;
        OnReady?.Invoke();
        Debug.Log(offlineFallback
            ? "[ClinicDataPreload] Ready (offline / timeout — using local saved data)."
            : "[ClinicDataPreload] Ready (cloud sync + cache warm).");
    }

    sealed class ClinicDataPreloadRunner : MonoBehaviour
    {
        bool running;
        GameObject overlayRoot;
        TMP_Text statusText;
        CanvasGroup menuBlocker;

        public void Begin()
        {
            if (running)
                return;
            running = true;
            StartCoroutine(Run());
        }

        IEnumerator Run()
        {
            EnsureOverlay();
            SetStatus("Loading clinic data…");

            // Let scene objects awaken (ProfileManager, etc.).
            yield return null;
            yield return null;

            if (ProfileManager.Instance == null)
            {
                GameObject pm = new GameObject("ProfileManager");
                pm.AddComponent<ProfileManager>();
            }

            FirebaseBootstrap.EnsureExists();

            bool online = ProgressionService.IsOnline();
            float firebaseTimeout = FirebaseReadyTimeoutSec;
            while (firebaseTimeout > 0f && !FirebaseBootstrap.Ready)
            {
                firebaseTimeout -= Time.unscaledDeltaTime;
                SetStatus(online ? "Connecting…" : "No internet — loading saved data…");
                yield return null;
            }

            if (!FirebaseBootstrap.Ready)
            {
                UsedOfflineFallback = true;
                SetStatus("Offline — using saved data…");
            }
            else
            {
                SetStatus(online ? "Syncing players…" : "Using saved data…");
                float pullTimeout = online ? CloudPullTimeoutOnlineSec : CloudPullTimeoutOfflineSec;
                while (pullTimeout > 0f && !FirebaseProfileSync.InitialCloudPullComplete)
                {
                    pullTimeout -= Time.unscaledDeltaTime;
                    yield return null;
                }

                if (!FirebaseProfileSync.InitialCloudPullComplete)
                    UsedOfflineFallback = true;
            }

            // SuperAdmin + local merge may still be settling one frame after pull.
            yield return null;
            SuperAdminBootstrap.Ensure();

            string profileId = ProgressionService.CurrentProfileId();
            if (string.IsNullOrEmpty(profileId) &&
                ProfileManager.Instance != null &&
                ProfileManager.Instance.Profiles != null &&
                ProfileManager.Instance.Profiles.Count > 0)
            {
                UserProfile first = ProfileManager.Instance.Profiles[0];
                if (first != null)
                    profileId = first.id;
            }

            if (!string.IsNullOrEmpty(profileId))
            {
                SetStatus("Preparing calendar…");
                // Spread heavy work across frames so Quest doesn't hard-freeze the splash.
                yield return null;
                ClinicScheduleService.WarmCache(profileId);
                yield return null;
                DateTime manila = ProgressionConfig.NowManila();
                ClinicScheduleService.GetOrBuildMonthMarks(profileId, manila.Year, manila.Month);
                yield return null;
            }

            ProgressionService.FlushPendingProgressSync();

            SetStatus(UsedOfflineFallback ? "Ready (offline)" : "Ready");
            yield return new WaitForSecondsRealtime(0.15f);

            HideOverlay();
            MarkReady(UsedOfflineFallback);
            running = false;
        }

        void EnsureOverlay()
        {
            if (overlayRoot != null)
            {
                overlayRoot.SetActive(true);
                return;
            }

            overlayRoot = new GameObject("ClinicDataPreloadOverlay", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
            Canvas canvas = overlayRoot.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 5000;
            CanvasScaler scaler = overlayRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);

            CanvasGroup cg = overlayRoot.GetComponent<CanvasGroup>();
            cg.blocksRaycasts = true;
            cg.interactable = true;
            menuBlocker = cg;

            GameObject dim = new GameObject("Dim", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dim.transform.SetParent(overlayRoot.transform, false);
            RectTransform dimRt = dim.GetComponent<RectTransform>();
            dimRt.anchorMin = Vector2.zero;
            dimRt.anchorMax = Vector2.one;
            dimRt.offsetMin = Vector2.zero;
            dimRt.offsetMax = Vector2.zero;
            Image dimImg = dim.GetComponent<Image>();
            dimImg.color = new Color(0.05f, 0.12f, 0.16f, 0.92f);
            dimImg.raycastTarget = true;

            GameObject labelGo = new GameObject("Status", typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            labelGo.transform.SetParent(overlayRoot.transform, false);
            RectTransform labelRt = labelGo.GetComponent<RectTransform>();
            labelRt.anchorMin = new Vector2(0.1f, 0.4f);
            labelRt.anchorMax = new Vector2(0.9f, 0.6f);
            labelRt.offsetMin = Vector2.zero;
            labelRt.offsetMax = Vector2.zero;
            statusText = labelGo.GetComponent<TextMeshProUGUI>();
            statusText.alignment = TextAlignmentOptions.Center;
            statusText.fontSize = 42f;
            statusText.color = Color.white;
            statusText.text = "Loading clinic data…";
            statusText.raycastTarget = false;

            DontDestroyOnLoad(overlayRoot);
        }

        void SetStatus(string message)
        {
            if (statusText != null)
                statusText.text = message ?? string.Empty;
        }

        void HideOverlay()
        {
            if (overlayRoot != null)
                overlayRoot.SetActive(false);
            if (menuBlocker != null)
            {
                menuBlocker.blocksRaycasts = false;
                menuBlocker.interactable = false;
            }
        }
    }
}
