using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Intro / cutscene input: pause is blocked so cinema cannot freeze stuck.
/// Left controller X skips the opening cutscene (Guided: previous Simulation cinema; Unguided: story), then the remaining unguided intro.
/// </summary>
public class IntroCutsceneGate : MonoBehaviour
{
    static IntroCutsceneGate active;
    InputAction skipButton;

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

        GameObject host = new GameObject("IntroCutsceneGate");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<IntroCutsceneGate>();
    }

    public static bool IsBlockingPause()
    {
        return IsIntroPlaying();
    }

    public static bool IsIntroPlaying()
    {
        return StoryCutsceneDirector.IsPlaying()
            || ObjectPlacementIntroDirector.IsIntroPlaying()
            || PenTraceIntroDirector.IsIntroPlaying()
            || BallDropIntroDirector.IsIntroPlaying()
            || ReactionLightIntroDirector.IsIntroPlaying();
    }

    public static bool TrySkipIntro()
    {
        if (StoryCutsceneDirector.TrySkip())
            return true;
        if (ObjectPlacementIntroDirector.TrySkipIntro())
            return true;
        if (PenTraceIntroDirector.TrySkipIntro())
            return true;
        if (BallDropIntroDirector.TrySkipIntro())
            return true;
        if (ReactionLightIntroDirector.TrySkipIntro())
            return true;
        return false;
    }

    void Awake()
    {
        if (active != null && active != this)
        {
            Destroy(gameObject);
            return;
        }

        active = this;
        skipButton = new InputAction(type: InputActionType.Button);
        skipButton.AddBinding("<XRController>{LeftHand}/primaryButton");
        skipButton.AddBinding("<XRController>{LeftHand}/buttonX");
        skipButton.AddBinding("<OculusTouchController>{LeftHand}/primaryButton");
        skipButton.AddBinding("<MetaQuestTouchPlusController>{LeftHand}/primaryButton");
        skipButton.Enable();
    }

    void OnDestroy()
    {
        if (active == this)
            active = null;

        if (skipButton != null)
        {
            skipButton.Disable();
            skipButton.Dispose();
        }
    }

    void Update()
    {
        if (skipButton == null || !skipButton.WasPressedThisFrame())
            return;
        if (!IsIntroPlaying())
            return;

        TrySkipIntro();
    }
}
