using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Samples.StarterAssets;

[DefaultExecutionOrder(30000)]
public class ColorSortWalk : MonoBehaviour
{
    /// <summary>When true, stick move/turn are ignored (intro / cutscene).</summary>
    public static bool MovementLocked { get; set; }

    [SerializeField] float moveSpeed = 3.5f;
    [SerializeField] float gravity = -9.81f;
    [SerializeField] float stickDeadzone = 0.15f;
    [SerializeField] float snapTurnDegrees = 45f;
    [SerializeField] float snapTurnCooldown = 0.35f;
    [Tooltip("Keep low so crates / conveyor legs cannot be stepped onto.")]
    [SerializeField] float maxStepOffset = 0.12f;

    XROrigin xrOrigin;
    CharacterController character;
    Transform head;
    InputAction leftStick;
    InputAction rightStick;
    float verticalVelocity;
    float nextSnapTime;
    bool noStepPropsApplied;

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
        // Guided Object Placement shares the Simulation scene and needs locomotion too.
        if (!scene.IsValid() || !ModuleScenes.IsColorSort(scene.name))
            return;

        if (FindAnyObjectByType<ColorSortWalk>() != null)
            return;

        GameObject host = new GameObject("ColorSortWalk");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ColorSortWalk>();
    }

    void Awake()
    {
        ResolveRig();
        ApplyNoStepProps();
        BindSticks();
        MuteXriMoveConflicts();
    }

    void OnEnable()
    {
        BindSticks();
        if (leftStick != null)
            leftStick.Enable();
        if (rightStick != null)
            rightStick.Enable();
    }

    void OnDisable()
    {
        if (leftStick != null)
            leftStick.Disable();
        if (rightStick != null)
            rightStick.Disable();
    }

    void OnDestroy()
    {
        DisposeStick(ref leftStick);
        DisposeStick(ref rightStick);
    }

    void Update()
    {
        if (GamePauseMenu.IsFrozen || MovementLocked)
            return;

        ResolveRig();
        MuteXriMoveConflicts();
        TurnFromRightStick();
        MoveFromLeftStick();
    }

    void MoveFromLeftStick()
    {
        if (xrOrigin == null)
            return;

        Vector2 input = ReadStick(leftStick);
        if (input.sqrMagnitude < 0.0001f && character == null)
            return;

        Transform origin = xrOrigin.Origin != null ? xrOrigin.Origin.transform : xrOrigin.transform;

        Vector3 forward = head != null ? head.forward : origin.forward;
        Vector3 right = head != null ? head.right : origin.right;
        forward.y = 0f;
        right.y = 0f;
        if (forward.sqrMagnitude < 0.001f)
            forward = origin.forward;
        if (right.sqrMagnitude < 0.001f)
            right = origin.right;
        forward.Normalize();
        right.Normalize();

        Vector3 wish = (forward * input.y + right * input.x) * moveSpeed;

        if (character != null && character.enabled)
        {
            if (character.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -1f;
            else
                verticalVelocity += gravity * Time.deltaTime;

            wish.y = verticalVelocity;
            character.Move(wish * Time.deltaTime);
            return;
        }

        origin.position += new Vector3(wish.x, 0f, wish.z) * Time.deltaTime;
    }

    void TurnFromRightStick()
    {
        if (xrOrigin == null || Time.time < nextSnapTime)
            return;

        Vector2 input = ReadStick(rightStick);
        if (Mathf.Abs(input.x) < 0.6f)
            return;

        float angle = input.x > 0f ? snapTurnDegrees : -snapTurnDegrees;
        if (!xrOrigin.RotateAroundCameraUsingOriginUp(angle))
        {
            Transform origin = xrOrigin.Origin != null ? xrOrigin.Origin.transform : xrOrigin.transform;
            origin.Rotate(0f, angle, 0f, Space.World);
        }

        nextSnapTime = Time.time + snapTurnCooldown;
    }

    Vector2 ReadStick(InputAction stick)
    {
        if (stick == null)
            return Vector2.zero;

        Vector2 input = stick.ReadValue<Vector2>();
        if (input.magnitude < stickDeadzone)
            return Vector2.zero;
        return Vector2.ClampMagnitude(input, 1f);
    }

    void ResolveRig()
    {
        if (xrOrigin == null)
            xrOrigin = FindFirstObjectByType<XROrigin>(FindObjectsInactive.Exclude);

        if (xrOrigin == null)
            return;

        if (head == null)
            head = xrOrigin.Camera != null ? xrOrigin.Camera.transform : Camera.main != null ? Camera.main.transform : null;

        if (character == null)
        {
            if (xrOrigin.Origin != null)
                character = xrOrigin.Origin.GetComponent<CharacterController>();
            if (character == null)
                character = xrOrigin.GetComponent<CharacterController>();
            if (character == null)
                character = xrOrigin.GetComponentInChildren<CharacterController>();
        }

        if (character != null)
        {
            if (!character.enabled)
                character.enabled = true;
            // Default XR prefab uses 0.5 — that climbs onto boxes / Leg_BL.
            if (character.stepOffset > maxStepOffset)
                character.stepOffset = maxStepOffset;
        }

        if (!noStepPropsApplied)
            ApplyNoStepProps();
    }

    /// <summary>
    /// Boxes stay tangible for grab/scoring via dedicated volumes; root colliders become
    /// triggers so CharacterController cannot step onto them. Oversized Leg_* box
    /// colliders on conveyors are disabled (visual posts remain).
    /// </summary>
    void ApplyNoStepProps()
    {
        noStepPropsApplied = true;

        MakeNamedBoxRootsTriggers("Yellow Box");
        MakeNamedBoxRootsTriggers("Red Box");
        MakeNamedBoxRootsTriggers("Green Box");
        MakeNamedBoxRootsTriggers("Blue Box");
        MakeNamedBoxRootsTriggers("Brown Box");

        ObjectPlacementStation station = FindFirstObjectByType<ObjectPlacementStation>(FindObjectsInactive.Exclude);
        if (station == null)
            return;

        DisableLegClimbColliders(station.conveyor);
        DisableLegClimbColliders(station.conveyorLeft);
    }

    static void MakeNamedBoxRootsTriggers(string objectName)
    {
        Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            Transform t = all[i];
            if (t == null || t.name != objectName)
                continue;

            // Skip tiny decorative mesh props (NPC / shelf models).
            if (t.localScale.x < 0.05f && t.localScale.y < 0.05f && t.localScale.z < 0.05f)
                continue;

            Collider[] cols = t.GetComponents<Collider>();
            for (int c = 0; c < cols.Length; c++)
            {
                if (cols[c] != null)
                    cols[c].isTrigger = true;
            }
        }
    }

    static void DisableLegClimbColliders(Transform conveyorRoot)
    {
        if (conveyorRoot == null)
            return;

        for (int i = 0; i < conveyorRoot.childCount; i++)
        {
            Transform child = conveyorRoot.GetChild(i);
            if (child == null)
                continue;

            string n = child.name;
            if (n != "Leg_BL" && n != "Leg_BR" && n != "Leg_FL" && n != "Leg_FR" &&
                n != "Leg_TunnelF" && n != "Leg_TunnelB")
                continue;

            Collider[] cols = child.GetComponents<Collider>();
            for (int c = 0; c < cols.Length; c++)
            {
                if (cols[c] != null)
                    cols[c].enabled = false;
            }
        }
    }

    void BindSticks()
    {
        if (leftStick == null)
        {
            leftStick = new InputAction(type: InputActionType.Value, binding: "<XRController>{LeftHand}/{Primary2DAxis}");
            leftStick.AddBinding("<XRController>{LeftHand}/thumbstick");
        }

        if (rightStick == null)
        {
            rightStick = new InputAction(type: InputActionType.Value, binding: "<XRController>{RightHand}/{Primary2DAxis}");
            rightStick.AddBinding("<XRController>{RightHand}/thumbstick");
        }
    }

    void MuteXriMoveConflicts()
    {
        ControllerInputActionManager[] managers = FindObjectsByType<ControllerInputActionManager>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < managers.Length; i++)
        {
            if (managers[i] != null && managers[i].enabled)
                managers[i].enabled = false;
        }

        ContinuousMoveProvider[] movers = FindObjectsByType<ContinuousMoveProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < movers.Length; i++)
        {
            if (movers[i] != null && movers[i].enabled)
                movers[i].enabled = false;
        }

        LocomotionProvider[] providers = FindObjectsByType<LocomotionProvider>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int i = 0; i < providers.Length; i++)
        {
            if (providers[i] != null && providers[i].enabled)
                providers[i].enabled = false;
        }
    }

    static void DisposeStick(ref InputAction action)
    {
        if (action == null)
            return;

        action.Disable();
        action.Dispose();
        action = null;
    }
}
