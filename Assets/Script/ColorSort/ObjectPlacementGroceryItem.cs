using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Grocery item: rides front item belt, stops at stopper, sorts by category box.
/// Input mode + optional timed window / approach-from-below (phase rules).
/// Grab with profile non-dominant hand only.
/// </summary>
[DisallowMultipleComponent]
public class ObjectPlacementGroceryItem : MonoBehaviour
{
    public const float TimedWindowSec = 2f;

    public string ItemId { get; private set; }
    public ObjectPlacementGroceryKind Kind { get; private set; }
    public ObjectPlacementInputMode InputMode { get; private set; }
    public bool RequireApproachFromBelow { get; private set; }
    public bool Resolved { get; private set; }
    public bool IsHeld => grab != null && grab.isSelected;
    public bool TimedWindowOpen { get; private set; }
    public bool IsFallingToMiss => fallingToMiss;

    ObjectPlacementPhaseIRound host;
    XRGrabInteractable grab;
    Rigidbody body;
    BoxCollider grabCollider;
    Transform beltRoot;
    Transform stopper;
    float beltDirection = 1f;
    float beltSpeed;
    bool onBelt = true;
    bool atStopper;
    bool grabWired;
    bool pendingReject;
    IXRSelectInteractor pendingInteractor;
    float timedDeadline;
    bool timedArmed;
    bool timedExpired;
    bool missedOnGround;
    bool droppedOffBelt;
    float droppedOffBeltAt;
    bool fallingToMiss;
    float fallingToMissAt;

    public void Configure(string id, ObjectPlacementGroceryKind kind)
    {
        ItemId = id;
        Kind = kind;
        InputMode = ObjectPlacementInputMode.GripOnly;
        RequireApproachFromBelow = false;
        EnsurePhysics();
    }

    public void ApplyPhaseRules(ObjectPlacementInputMode mode, bool approachFromBelow)
    {
        InputMode = mode;
        RequireApproachFromBelow = approachFromBelow;
        timedArmed = false;
        timedExpired = false;
        TimedWindowOpen = false;
        timedDeadline = 0f;
    }

    public void Bind(ObjectPlacementPhaseIRound round)
    {
        host = round;
        EnsurePhysics();
        if (grab != null)
            grab.throwOnDetach = host != null && host.UseCatchFlow;
    }

    public void PlaceOnBelt(Transform spawn, Transform belt, float direction, float speed, Transform beltStopper)
    {
        Resolved = false;
        missedOnGround = false;
        droppedOffBelt = false;
        droppedOffBeltAt = 0f;
        fallingToMiss = false;
        fallingToMissAt = 0f;
        atStopper = false;
        onBelt = true;
        host?.LeaveBeltQueue(this);
        beltRoot = belt;
        stopper = beltStopper;
        beltDirection = Mathf.Sign(direction) == 0f ? 1f : Mathf.Sign(direction);
        beltSpeed = speed;

        Vector3 pos = spawn != null ? spawn.position : (belt != null ? belt.position + Vector3.up * 0.05f : transform.position);
        Quaternion rot = spawn != null ? spawn.rotation : Quaternion.identity;
        transform.SetParent(null, true);
        transform.SetPositionAndRotation(pos, rot);

        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        gameObject.SetActive(true);
        if (grab != null)
            grab.enabled = true;
    }

    public void SetBeltSpeed(float speed)
    {
        beltSpeed = speed;
    }

    void OnDestroy()
    {
        if (grab != null && grabWired)
        {
            grab.selectEntered.RemoveListener(OnGrabbed);
            grab.selectExited.RemoveListener(OnReleased);
        }
    }

    void EnsurePhysics()
    {
        Collider[] childCols = GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < childCols.Length; i++)
        {
            if (childCols[i] != null && childCols[i].gameObject != gameObject)
                Object.Destroy(childCols[i]);
        }

        if (grabCollider == null)
            grabCollider = GetComponent<BoxCollider>();
        if (grabCollider == null)
            grabCollider = gameObject.AddComponent<BoxCollider>();

        Bounds bounds = new Bounds(transform.position, Vector3.one * 0.08f);
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        bool has = false;
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i] == null)
                continue;
            if (!has)
            {
                bounds = renderers[i].bounds;
                has = true;
            }
            else
                bounds.Encapsulate(renderers[i].bounds);
        }

        if (has)
        {
            grabCollider.center = transform.InverseTransformPoint(bounds.center);
            Vector3 lossy = transform.lossyScale;
            grabCollider.size = new Vector3(
                bounds.size.x / Mathf.Max(0.0001f, Mathf.Abs(lossy.x)),
                bounds.size.y / Mathf.Max(0.0001f, Mathf.Abs(lossy.y)),
                bounds.size.z / Mathf.Max(0.0001f, Mathf.Abs(lossy.z)));
        }

        grabCollider.isTrigger = false;

        body = GetComponent<Rigidbody>();
        if (body == null)
            body = gameObject.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;

        grab = GetComponent<XRGrabInteractable>();
        if (grab == null)
            grab = gameObject.AddComponent<XRGrabInteractable>();

        grab.movementType = XRBaseInteractable.MovementType.Instantaneous;
        grab.useDynamicAttach = true;
        grab.throwOnDetach = host != null && host.UseCatchFlow;
        grab.attachEaseInTime = 0f;
        grab.selectMode = InteractableSelectMode.Single;
        grab.colliders.Clear();
        grab.colliders.Add(grabCollider);
        ObjectPlacementHandOnlyFilter.AttachTo(grab);

        if (!grabWired)
        {
            grab.selectEntered.AddListener(OnGrabbed);
            grab.selectExited.AddListener(OnReleased);
            grabWired = true;
        }
    }

    void Update()
    {
        if (Resolved || GamePauseMenu.IsFrozen)
        {
            TickMissedGroundSettle();
            TickDropOffVanish();
            return;
        }

        if (fallingToMiss)
        {
            TickMissedGroundSettle();
            TickGroundMiss();
            return;
        }

        TickTimedWindow();
        TickMissedGroundSettle();
        TickDropOffVanish();

        if (IsHeld || beltRoot == null)
            return;

        // Belts only move after Btn_Start_World starts the conveyor.
        if (host != null && !host.BeltIsRunning)
            return;

        if (host != null && host.UseCatchFlow)
        {
            if (!onBelt)
                return;

            Vector3 catchDelta = beltRoot.right * (beltSpeed * beltDirection * Time.deltaTime);
            transform.position += catchDelta;
            if (PassedCatchPoint())
                host.CollectUnpicked(this);
            return;
        }

        if (atStopper)
        {
            // Track assigned queue slot; slides forward when the front item is taken.
            FollowQueueSlot(false);
            return;
        }

        if (!onBelt)
            return;

        // Queue full — item belt and in-transit items freeze until the line moves again.
        if (host != null && host.ItemBeltMotionPaused)
        {
            ZeroVelocity();
            return;
        }

        // Ride belt until queue zone, then join line without overlapping.
        if (InQueueZone() && host != null)
        {
            if (host.BeltQueueHasRoom)
            {
                int slot = host.JoinBeltQueue(this);
                if (slot >= 0)
                {
                    FollowQueueSlot(false);
                    return;
                }
            }

            // Queue full — stay put mid-belt; do not stack on the stopper.
            ZeroVelocity();
            return;
        }

        Vector3 delta = beltRoot.right * (beltSpeed * beltDirection * Time.deltaTime);
        transform.position += delta;
    }

    bool PassedCatchPoint()
    {
        if (beltRoot == null || stopper == null)
            return false;

        // Ride past the stopper so the grocery clears the belt lip, then falls.
        Vector3 along = beltRoot.right * beltDirection;
        float past = Vector3.Dot(transform.position - stopper.position, along);
        return past >= 0.16f;
    }

    void TickMissedGroundSettle()
    {
        if (!missedOnGround || body == null || body.isKinematic)
            return;

        if (transform.position.y < -0.2f)
        {
            Vector3 p = transform.position;
            p.y = 0.04f;
            transform.position = p;
            ZeroVelocity();
            return;
        }

        if (body.linearVelocity.sqrMagnitude > 0.04f)
            return;

        RaycastHit hit;
        if (Physics.Raycast(transform.position + Vector3.up * 0.05f, Vector3.down, out hit, 1.5f))
        {
            Vector3 p = transform.position;
            p.y = hit.point.y + 0.04f;
            transform.position = p;
        }

        ZeroVelocity();
    }

    void TickGroundMiss()
    {
        if (!fallingToMiss || Resolved || GamePauseMenu.IsFrozen)
            return;

        if (!IsAtBottom())
            return;

        ResolveMissAtBottom();
    }

    void TickDropOffVanish()
    {
        if (!droppedOffBelt || !Resolved || !gameObject.activeSelf || GamePauseMenu.IsFrozen)
            return;

        float age = Time.time - droppedOffBeltAt;
        if (age < 0.18f)
            return;

        gameObject.SetActive(false);
    }

    bool IsAtBottom()
    {
        float age = Time.time - fallingToMissAt;
        if (age < 0.12f)
            return false;

        bool settled = body == null || body.isKinematic || body.linearVelocity.sqrMagnitude <= 0.06f;
        if (IsInsideTrashBin())
        {
            Transform bin = ObjectPlacementTrashBin.FindExisting();
            if (bin != null)
            {
                float localY = bin.InverseTransformPoint(transform.position).y;
                if (localY <= 0.24f && (settled || age >= 0.85f))
                    return true;
            }
        }

        float beltY = beltRoot != null ? beltRoot.position.y : 1.05f;
        bool belowBelt = transform.position.y <= beltY - 0.32f;
        if (belowBelt && settled)
            return true;

        return age >= 1.8f;
    }

    void ResolveMissAtBottom()
    {
        if (Resolved)
            return;

        Resolved = true;
        fallingToMiss = false;
        missedOnGround = true;
        droppedOffBeltAt = Time.time;
        host?.OnItemResolved(this, false);
    }

    bool IsInsideTrashBin()
    {
        Transform bin = ObjectPlacementTrashBin.FindExisting();
        if (bin == null)
            return false;

        Vector3 local = bin.InverseTransformPoint(transform.position);
        float radius = ObjectPlacementTrashBinFactory.OuterRadius - 0.01f;
        return local.y >= 0.02f
            && local.y <= ObjectPlacementTrashBinFactory.Height + 0.04f
            && (local.x * local.x + local.z * local.z) <= radius * radius;
    }

    bool InQueueZone()
    {
        if (host == null)
            return stopper != null && Vector3.Distance(transform.position, stopper.position) < 0.55f;

        // Enter queue when near the front slot / stopper — not mid-belt.
        Vector3 front = host.GetBeltQueueSlotWorld(0);
        float reach = 0.28f + ObjectPlacementPhaseIRound.MaxBeltQueue * 0.02f;
        if (stopper != null)
            reach = Mathf.Max(reach, Vector3.Distance(front, stopper.position) + 0.12f);
        return Vector3.Distance(transform.position, front) <= reach;
    }

    void FollowQueueSlot(bool snapIfClose)
    {
        if (host == null)
            return;

        // Already requeued (incl. miss overflow) or newly joining under MaxBeltQueue.
        if (!host.IsInBeltQueue(this))
        {
            if (host.JoinBeltQueue(this) < 0 && !atStopper)
                return;
        }

        Vector3 target = host.GetBeltQueueWorldPosition(this);
        float dist = Vector3.Distance(transform.position, target);
        if (snapIfClose || dist < 0.03f)
        {
            transform.position = target;
            atStopper = true;
            onBelt = false;
            ZeroVelocity();
            return;
        }

        MoveToward(target, Mathf.Max(beltSpeed, 0.45f));
        if (Vector3.Distance(transform.position, target) < 0.03f)
        {
            transform.position = target;
            atStopper = true;
            onBelt = false;
            ZeroVelocity();
        }
    }

    void MoveToward(Vector3 target, float speed)
    {
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.deltaTime);
        ZeroVelocity();
    }

    void ZeroVelocity()
    {
        if (body == null)
            return;
        body.isKinematic = true;
        body.useGravity = false;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
    }

    void SnapToStopper()
    {
        if (host != null)
        {
            host.JoinBeltQueue(this);
            transform.position = host.GetBeltQueueWorldPosition(this);
        }
        else if (stopper != null)
        {
            Vector3 p = transform.position;
            Vector3 stop = stopper.position;
            if (beltRoot != null)
            {
                Vector3 local = beltRoot.InverseTransformPoint(stop);
                local.y = beltRoot.InverseTransformPoint(p).y;
                local.x -= beltDirection * 0.06f;
                p = beltRoot.TransformPoint(local);
            }
            else
            {
                p = stop + Vector3.up * 0.04f;
            }

            transform.position = p;
        }

        atStopper = true;
        onBelt = false;
        ZeroVelocity();
    }

    void LateUpdate()
    {
        if (pendingInteractor != null && grab != null && grab.isSelected && grab.interactionManager != null)
            grab.interactionManager.SelectExit(pendingInteractor, grab);

        pendingInteractor = null;

        if (pendingReject)
        {
            pendingReject = false;
            if (atStopper)
                onBelt = false;
            else
                onBelt = true;

            if (body != null)
            {
                body.isKinematic = true;
                body.useGravity = false;
            }
        }
    }

    void TickTimedWindow()
    {
        if (!ObjectPlacementControllerInput.IsTimedMode(InputMode) || Resolved || IsHeld || timedExpired)
            return;

        // Arm when this item is front of the belt queue (ready to grab).
        if (!timedArmed)
        {
            if (host == null || !host.IsFrontOfBeltQueue(this))
                return;
            timedArmed = true;
            TimedWindowOpen = true;
            timedDeadline = Time.time + TimedWindowSec;
            host.OnTimedWindowArmed(this);
            return;
        }

        if (Time.time <= timedDeadline)
            return;

        timedExpired = true;
        TimedWindowOpen = false;
        host?.OnTimedWindowExpired(this);
        timedArmed = false;
        timedExpired = false;
        if (host != null && host.UseCatchFlow)
            return;

        // Guided teaching: send to back of line and clear timer for a fresh arm later.
        ReturnToStopper();
    }

    void OnGrabbed(SelectEnterEventArgs args)
    {
        if (Resolved || fallingToMiss || GamePauseMenu.IsFrozen)
        {
            pendingReject = true;
            pendingInteractor = args.interactorObject;
            return;
        }

        if (!ObjectPlacementHandOnlyFilter.AllowsHandGrab(args.interactorObject, grab))
        {
            pendingReject = true;
            pendingInteractor = args.interactorObject;
            return;
        }

        bool left = IsLeftHand(args.interactorObject);
        if (!ProfileManager.MatchesNonDominantHand(left))
        {
            pendingReject = true;
            pendingInteractor = args.interactorObject;
            host?.OnWrongControl(this);
            return;
        }

        if (!ObjectPlacementControllerInput.TryValidate(InputMode, args.interactorObject, out string failHint))
        {
            pendingReject = true;
            pendingInteractor = args.interactorObject;
            host?.OnWrongInputMode(this, failHint);
            return;
        }

        if (RequireApproachFromBelow && !IsApproachingFromBelow(args.interactorObject))
        {
            pendingReject = true;
            pendingInteractor = args.interactorObject;
            host?.OnWrongInputMode(this, "APPROACH FROM BELOW");
            return;
        }

        if (ObjectPlacementControllerInput.IsTimedMode(InputMode) && timedArmed && Time.time > timedDeadline)
        {
            pendingReject = true;
            pendingInteractor = args.interactorObject;
            host?.OnWrongInputMode(this, "TOO SLOW");
            return;
        }

        TimedWindowOpen = false;
        onBelt = false;
        atStopper = false;
        host?.LeaveBeltQueue(this);
        if (body != null)
        {
            body.isKinematic = true;
            body.useGravity = false;
        }
    }

    bool IsApproachingFromBelow(IXRSelectInteractor interactor)
    {
        if (interactor == null)
            return false;

        Bounds b = new Bounds(transform.position, Vector3.one * 0.08f);
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        if (renderers != null && renderers.Length > 0)
        {
            b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++)
                b.Encapsulate(renderers[i].bounds);
        }

        Vector3 hand = interactor.transform.position;
        // Must be under the item center and roughly aligned in XZ.
        if (hand.y > b.center.y - 0.01f)
            return false;

        Vector3 flat = hand - b.center;
        flat.y = 0f;
        return flat.magnitude <= Mathf.Max(0.14f, b.extents.x + 0.08f);
    }

    void OnReleased(SelectExitEventArgs args)
    {
        if (Resolved || pendingReject)
            return;

        if (body != null)
        {
            body.isKinematic = false;
            body.useGravity = true;
            if (host == null || !host.UseCatchFlow)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
            }
        }

        // Score after a short settle so bounds overlap the bin.
        if (host != null)
            host.RequestScoreCheck(this);
    }

    public void StayMissedOnGround()
    {
        if (Resolved || fallingToMiss)
            return;

        BeginFallToMiss(true);
        if (body != null)
        {
            body.isKinematic = false;
            body.useGravity = true;
        }
    }

    public void DropOffBelt()
    {
        if (Resolved || fallingToMiss)
            return;

        droppedOffBelt = true;
        droppedOffBeltAt = Time.time;
        BeginFallToMiss(true);

        if (body != null)
        {
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            Vector3 along = beltRoot != null ? beltRoot.right * beltDirection : Vector3.left;
            body.linearVelocity = along * Mathf.Max(0.12f, beltSpeed) + Vector3.down * 0.45f;
            body.angularVelocity = new Vector3(
                Random.Range(-1.4f, 1.4f),
                Random.Range(-0.8f, 0.8f),
                Random.Range(-1.4f, 1.4f));
        }
    }

    void BeginFallToMiss(bool hideGrab)
    {
        fallingToMiss = true;
        fallingToMissAt = Time.time;
        missedOnGround = true;
        onBelt = false;
        atStopper = false;
        host?.LeaveBeltQueue(this);

        if (hideGrab && grab != null)
        {
            if (grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            grab.enabled = false;
        }

        transform.SetParent(null, true);

        if (body != null)
        {
            body.isKinematic = false;
            body.useGravity = true;
        }
    }

    public void SettleInCatch(Transform box)
    {
        DropOffBelt();
    }

    public void SettleInBox(Transform box, bool correct)
    {
        Resolved = true;
        missedOnGround = false;
        onBelt = false;
        atStopper = false;
        host?.LeaveBeltQueue(this);

        if (grab != null)
        {
            if (grab.isSelected && grab.interactionManager != null)
                grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
            grab.enabled = false;
        }

        ZeroVelocity();

        if (box != null)
        {
            // Place in box local space above the visible floor — collider centers
            // (especially Red Box) often sit low and bury meshes in world space.
            transform.SetParent(box, false);
            Transform floor = box.Find("Floor");
            Vector3 local;
            if (floor != null)
            {
                local = floor.localPosition + new Vector3(
                    Random.Range(-0.09f, 0.09f),
                    0.08f + Random.Range(0f, 0.06f),
                    Random.Range(-0.09f, 0.09f));
            }
            else
            {
                local = new Vector3(
                    Random.Range(-0.1f, 0.1f),
                    0.16f + Random.Range(0f, 0.08f),
                    Random.Range(-0.1f, 0.1f));
            }

            transform.localPosition = local;
            transform.localRotation = Quaternion.Euler(
                Random.Range(-18f, 18f),
                Random.Range(0f, 360f),
                Random.Range(-18f, 18f));
        }

        gameObject.SetActive(true);
        host?.OnItemResolved(this, correct);
    }

    public void ReturnToStopper()
    {
        if (Resolved)
            return;

        atStopper = false;
        onBelt = true;
        if (host != null)
        {
            // Always last in this set's line so misses never stack on the front.
            host.RequeueAtEnd(this);
            FollowQueueSlot(true);
        }
        else
        {
            SnapToStopper();
        }

        ZeroVelocity();
        if (grab != null)
            grab.enabled = true;
    }

    public void ForceResolve()
    {
        fallingToMiss = false;
        Resolved = true;
        if (grab != null && grab.isSelected && grab.interactionManager != null)
            grab.interactionManager.CancelInteractableSelection((IXRSelectInteractable)grab);
        if (grab != null)
            grab.enabled = false;
    }

    static bool IsLeftHand(IXRInteractor interactor)
    {
        if (interactor == null)
            return true;

        if (interactor is IXRSelectInteractor select)
        {
            if (select.handedness == InteractorHandedness.Left)
                return true;
            if (select.handedness == InteractorHandedness.Right)
                return false;
        }

        Transform t = interactor.transform;
        while (t != null)
        {
            string n = t.name;
            if (n.IndexOf("left", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (n.IndexOf("right", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return false;
            t = t.parent;
        }

        return true;
    }
}
