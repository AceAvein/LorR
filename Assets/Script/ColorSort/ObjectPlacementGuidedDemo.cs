using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Super-Guided visual demo (no cinema, Dr stays put):
/// fruit → yellow, veg → red, then yellow + red boxes ride the left conveyor.
/// </summary>
public class ObjectPlacementGuidedDemo : MonoBehaviour
{
    const float BeltPullback = 0.08f;
    const float ToBoxSeconds = 1.05f;
    const float BoxRideDistance = 1.25f;

    ObjectPlacementStation station;
    ObjectPlacementConveyorController conveyor;
    readonly List<GameObject> placedProps = new List<GameObject>();
    int fruitInBox;
    int vegInBox;

    public static ObjectPlacementGuidedDemo Ensure(MonoBehaviour host)
    {
        if (host == null)
            return null;
        ObjectPlacementGuidedDemo demo = host.GetComponent<ObjectPlacementGuidedDemo>();
        if (demo == null)
            demo = host.gameObject.AddComponent<ObjectPlacementGuidedDemo>();
        demo.Bind();
        return demo;
    }

    void Bind()
    {
        if (station == null)
            station = Object.FindAnyObjectByType<ObjectPlacementStation>();
        if (conveyor == null && station != null)
            conveyor = station.GetComponent<ObjectPlacementConveyorController>();
        if (conveyor == null)
            conveyor = Object.FindAnyObjectByType<ObjectPlacementConveyorController>();
    }

    /// <summary>Phase I sort only — fruit → yellow, veg → red. Call box delivery after dialogue.</summary>
    public IEnumerator PlaySortDemo()
    {
        Bind();
        ClearProps();
        fruitInBox = 0;
        vegInBox = 0;

        yield return PlayItemBeat("Fruit_banana", ObjectPlacementGroceryKind.Fruit);
        yield return PlayItemBeat("Veg_tomato", ObjectPlacementGroceryKind.Vegetable);

        if (conveyor != null)
            conveyor.StopConveyors();
    }

    /// <summary>Phase I boxes onto left conveyor (after Dr explains box delivery).</summary>
    public IEnumerator PlayBoxDeliveryThenCleanup()
    {
        Bind();
        yield return PlayBoxDeliveryDemo();
        ClearProps();
        if (conveyor != null)
        {
            conveyor.StopConveyors();
            conveyor.ResetLeftBeltDirection();
        }
    }

    /// <summary>Full Phase I demo (sort + boxes). Prefer split + dialogue between steps.</summary>
    public IEnumerator PlayPhase1Demo()
    {
        yield return PlaySortDemo();
        yield return PlayBoxDeliveryThenCleanup();
    }

    IEnumerator PlayItemBeat(string id, ObjectPlacementGroceryKind kind)
    {
        Transform box = ResolveBox(kind);
        Transform itemBelt = station != null ? station.ItemBelt : null;
        float flowDir = -1f;
        Vector3 spawn = ObjectPlacementStation.BeltSpawnPoint(itemBelt, flowDir);
        Vector3 stopper = ObjectPlacementStation.BeltStopPoint(itemBelt, flowDir, BeltPullback);
        int stack = kind == ObjectPlacementGroceryKind.Fruit ? fruitInBox : vegInBox;
        Vector3 seat = GetBoxSeat(box, stopper, stack);

        GameObject prop = SpawnProp(id, kind, spawn);
        yield return RideOnItemBelt(prop, spawn, stopper, flowDir);
        yield return MoveArc(prop != null ? prop.transform : null, seat, ToBoxSeconds, spin: true);
        SettleInBox(prop, box, seat);
        if (kind == ObjectPlacementGroceryKind.Fruit)
            fruitInBox++;
        else
            vegInBox++;
        yield return new WaitForSeconds(0.35f);
    }

    IEnumerator PlayBoxDeliveryDemo()
    {
        if (station == null)
            yield break;

        Transform yellow = station.yellowBox;
        Transform red = station.redBox;
        Transform boxBelt = station.beltSurfaceLeft != null ? station.beltSurfaceLeft : station.conveyorLeft;
        if (boxBelt == null)
            boxBelt = station.beltSurface != null ? station.beltSurface : station.conveyor;
        if (boxBelt == null || (yellow == null && red == null))
            yield break;

        float rideDir = GetBoxRideDirection(boxBelt);
        Vector3 seat = GetFrontBeltSeat(boxBelt, -0.15f);

        BoxPose yellowPose = Capture(yellow);
        BoxPose redPose = Capture(red);

        if (yellow != null)
        {
            PrepareBox(yellow);
            Detach(yellow, yellowPose);
            yield return MoveArc(yellow, seat, ToBoxSeconds + 0.15f, spin: false);
            SeatOnBelt(yellow, boxBelt, seat, yellowPose);
            yield return RideBox(yellow, boxBelt, rideDir, BoxRideDistance);
            if (yellow != null)
                yellow.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.3f);
        }

        if (red != null)
        {
            Vector3 redSeat = seat;
            if (yellowPose.valid)
                redSeat = GetAdjacentSeat(boxBelt, yellowPose.worldPos);
            PrepareBox(red);
            Detach(red, redPose);
            yield return MoveArc(red, redSeat, ToBoxSeconds + 0.15f, spin: false);
            SeatOnBelt(red, boxBelt, redSeat, redPose);
            yield return RideBox(red, boxBelt, rideDir, BoxRideDistance);
            if (red != null)
                red.gameObject.SetActive(false);
            yield return new WaitForSeconds(0.3f);
        }

        if (conveyor != null)
            conveyor.StopConveyors();

        Restore(yellow, yellowPose);
        Restore(red, redPose);
    }

    IEnumerator RideOnItemBelt(GameObject prop, Vector3 start, Vector3 end, float flowDir)
    {
        if (prop == null)
            yield break;

        Transform belt = station != null ? station.ItemBelt : null;
        float speed = conveyor != null ? Mathf.Max(0.10f, conveyor.BeltFlowSpeed) : 0.10f;
        if (conveyor != null)
            conveyor.StartConveyors();

        if (belt == null)
        {
            prop.transform.position = end;
            if (conveyor != null)
                conveyor.StopConveyors();
            yield break;
        }

        Vector3 localStart = belt.InverseTransformPoint(start);
        Vector3 localEnd = belt.InverseTransformPoint(end);
        float topY = ObjectPlacementStation.GetBeltTopLocalY(belt);
        localStart.y = topY;
        localEnd.y = topY;
        localStart.z = 0f;
        localEnd.z = 0f;

        float minX, maxX;
        ObjectPlacementStation.GetBeltLocalXRange(belt, out minX, out maxX);
        float inset = Mathf.Max(0.05f, BeltPullback);
        if (flowDir < 0f)
        {
            localStart.x = maxX - inset;
            localEnd.x = minX + inset;
        }
        else
        {
            localStart.x = minX + inset;
            localEnd.x = maxX - inset;
        }

        prop.transform.position = belt.TransformPoint(localStart);
        float dist = Mathf.Abs(localEnd.x - localStart.x);
        float traveled = 0f;
        float sign = localEnd.x >= localStart.x ? 1f : -1f;
        while (prop != null && traveled < dist - 0.001f)
        {
            float step = Mathf.Min(speed * Time.deltaTime, dist - traveled);
            traveled += step;
            Vector3 local = localStart;
            local.x = localStart.x + sign * traveled;
            prop.transform.position = belt.TransformPoint(local);
            yield return null;
        }

        if (prop != null)
            prop.transform.position = belt.TransformPoint(localEnd);
        if (conveyor != null)
            conveyor.StopConveyors();
    }

    IEnumerator RideBox(Transform target, Transform belt, float direction, float distance)
    {
        if (target == null || belt == null)
            yield break;

        float speed = conveyor != null ? Mathf.Max(0.10f, conveyor.BeltFlowSpeed * 1.5f) : 0.15f;
        // Match crate travel: FlowMarks / BeltSurface scroll with the box (opposite of intro cutscene flip).
        float beltVisualDir = Mathf.Sign(direction) == 0f ? -1f : Mathf.Sign(direction);
        if (conveyor != null)
        {
            conveyor.SetLeftBeltDirection(beltVisualDir);
            conveyor.StartConveyors();
            conveyor.SetLeftBeltActive(true);
        }

        Vector3 axis = belt.right * beltVisualDir;
        float moved = 0f;
        while (target != null && target.gameObject.activeInHierarchy && moved < distance)
        {
            float step = speed * Time.deltaTime;
            target.position += axis * step;
            moved += step;
            yield return null;
        }

        if (conveyor != null)
        {
            conveyor.StopConveyors();
            conveyor.ResetLeftBeltDirection();
        }
    }

    static IEnumerator MoveArc(Transform target, Vector3 end, float duration, bool spin)
    {
        if (target == null)
            yield break;
        Vector3 start = target.position;
        Vector3 mid = Vector3.Lerp(start, end, 0.5f) + Vector3.up * 0.45f;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / Mathf.Max(0.01f, duration));
            float e = u * u * (3f - 2f * u);
            Vector3 a = Vector3.Lerp(start, mid, e);
            Vector3 b = Vector3.Lerp(mid, end, e);
            target.position = Vector3.Lerp(a, b, e);
            if (spin)
                target.Rotate(0f, 110f * Time.deltaTime, 0f, Space.World);
            yield return null;
        }
        target.position = end;
    }

    GameObject SpawnProp(string id, ObjectPlacementGroceryKind kind, Vector3 worldPos)
    {
        ObjectPlacementItemLibrary.EnsureLoaded();
        GameObject template = FindTemplate(id, kind);
        GameObject go = template != null
            ? ObjectPlacementItemLibrary.Spawn(template, kind, null)
            : ObjectPlacementGroceryFactory.Create(
                id.Replace("Fruit_", string.Empty).Replace("Veg_", string.Empty), kind);
        if (go == null)
            return null;

        go.name = "GuidedDemo_" + id;
        go.transform.SetParent(null, true);
        go.transform.position = worldPos;
        go.transform.rotation = Quaternion.identity;

        var grab = go.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grab != null)
        {
            grab.enabled = false;
            Destroy(grab);
        }

        Collider[] cols = go.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
        {
            cols[i].enabled = true;
            cols[i].isTrigger = true;
        }

        Rigidbody rb = go.GetComponent<Rigidbody>();
        if (rb == null)
            rb = go.GetComponentInChildren<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = true;
            rb.useGravity = false;
            rb.detectCollisions = true;
        }

        return go;
    }

    static GameObject FindTemplate(string id, ObjectPlacementGroceryKind kind)
    {
        ObjectPlacementItemLibrary.EnsureLoaded();
        GameObject[] pool = ObjectPlacementItemLibrary.ForKind(kind);
        if (pool == null || pool.Length == 0)
            return null;
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null && pool[i].name == id)
                return pool[i];
        }

        string key = id.Replace("Fruit_", string.Empty).Replace("Veg_", string.Empty);
        for (int i = 0; i < pool.Length; i++)
        {
            if (pool[i] != null &&
                pool[i].name.IndexOf(key, System.StringComparison.OrdinalIgnoreCase) >= 0)
                return pool[i];
        }
        return pool[0];
    }

    Transform ResolveBox(ObjectPlacementGroceryKind kind)
    {
        if (station == null)
            return null;
        switch (ObjectPlacementPhaseConfig.BoxForKind(kind))
        {
            case ObjectPlacementSortBox.BoxId.Red: return station.redBox;
            default: return station.yellowBox;
        }
    }

    static Vector3 GetBoxSeat(Transform box, Vector3 fallback, int stackIndex)
    {
        if (box == null)
            return fallback + Vector3.up * 0.2f;
        float y = 0.12f + stackIndex * 0.08f;
        float x = (stackIndex % 2 == 0) ? -0.06f : 0.06f;
        float z = (stackIndex < 2) ? 0.04f : -0.04f;
        return box.TransformPoint(new Vector3(x, y, z));
    }

    void SettleInBox(GameObject prop, Transform box, Vector3 worldSeat)
    {
        if (prop == null)
            return;
        if (box != null)
            prop.transform.SetParent(box, true);
        prop.transform.position = worldSeat;
        Collider[] cols = prop.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < cols.Length; i++)
            cols[i].enabled = false;
        if (!placedProps.Contains(prop))
            placedProps.Add(prop);
    }

    void ClearProps()
    {
        for (int i = 0; i < placedProps.Count; i++)
        {
            if (placedProps[i] != null)
                Destroy(placedProps[i]);
        }
        placedProps.Clear();
        fruitInBox = 0;
        vegInBox = 0;
    }

    float GetBoxRideDirection(Transform belt)
    {
        if (station == null || belt == null)
            return 1f;
        Transform tunnel = station.supplyBoxLeft;
        if (tunnel == null && station.conveyorLeft != null)
            tunnel = station.conveyorLeft.Find("ExitTunnel");
        if (tunnel == null)
            return 1f;
        Vector3 toTunnel = tunnel.position - belt.position;
        return Vector3.Dot(toTunnel, belt.right) >= 0f ? 1f : -1f;
    }

    static Vector3 GetFrontBeltSeat(Transform belt, float alongLocalX)
    {
        return belt.TransformPoint(new Vector3(alongLocalX, 0.12f, 0f));
    }

    static Vector3 GetAdjacentSeat(Transform belt, Vector3 yellowWorldSeat)
    {
        Vector3 along = belt.right;
        along.y = 0f;
        if (along.sqrMagnitude < 0.0001f)
            along = Vector3.right;
        along.Normalize();
        Vector3 seat = yellowWorldSeat + along * 0.55f;
        Vector3 local = belt.InverseTransformPoint(seat);
        local.y = 0.12f;
        local.z = 0f;
        local.x = Mathf.Clamp(local.x, -0.95f, 0.95f);
        return belt.TransformPoint(local);
    }

    struct BoxPose
    {
        public bool valid;
        public Transform parent;
        public Vector3 localPos;
        public Quaternion localRot;
        public Vector3 localScale;
        public Vector3 worldPos;
        public Vector3 lossyScale;
        public Rigidbody body;
        public bool wasKinematic;
        public bool usedGravity;
        public bool detectCollisions;
    }

    static BoxPose Capture(Transform box)
    {
        BoxPose s = new BoxPose();
        if (box == null)
            return s;
        s.valid = true;
        s.parent = box.parent;
        s.localPos = box.localPosition;
        s.localRot = box.localRotation;
        s.localScale = box.localScale;
        s.worldPos = box.position;
        s.lossyScale = box.lossyScale;
        s.body = box.GetComponent<Rigidbody>();
        if (s.body != null)
        {
            s.wasKinematic = s.body.isKinematic;
            s.usedGravity = s.body.useGravity;
            s.detectCollisions = s.body.detectCollisions;
        }
        return s;
    }

    static void PrepareBox(Transform box)
    {
        if (box == null)
            return;
        Rigidbody body = box.GetComponent<Rigidbody>();
        if (body == null)
            return;
        body.linearVelocity = Vector3.zero;
        body.angularVelocity = Vector3.zero;
        body.isKinematic = true;
        body.useGravity = false;
        body.detectCollisions = false;
    }

    static void Detach(Transform box, BoxPose s)
    {
        if (box == null || !s.valid)
            return;
        box.SetParent(null, true);
        box.localScale = s.lossyScale;
    }

    static void SeatOnBelt(Transform box, Transform belt, Vector3 worldSeat, BoxPose s)
    {
        if (box == null || belt == null)
            return;
        if (box.parent != null)
            box.SetParent(null, true);
        box.position = worldSeat;
        box.rotation = Quaternion.Euler(0f, belt.eulerAngles.y, 0f);
        box.localScale = s.valid ? s.lossyScale : box.localScale;
    }

    static void Restore(Transform box, BoxPose s)
    {
        if (box == null || !s.valid)
            return;
        box.gameObject.SetActive(true);
        box.SetParent(s.parent, false);
        box.localPosition = s.localPos;
        box.localRotation = s.localRot;
        box.localScale = s.localScale;
        if (s.body != null)
        {
            s.body.isKinematic = s.wasKinematic;
            s.body.useGravity = s.usedGravity;
            s.body.detectCollisions = s.detectCollisions;
            s.body.linearVelocity = Vector3.zero;
            s.body.angularVelocity = Vector3.zero;
        }

        ObjectPlacementSortBox sort = box.GetComponent<ObjectPlacementSortBox>();
        if (sort != null)
            sort.ResetToHomeForGuided();
    }
}
