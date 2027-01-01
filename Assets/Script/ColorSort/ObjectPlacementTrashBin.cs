using UnityEngine;

/// <summary>
/// Placeable black trash bin. Move this object in the scene; runtime never resets its pose.
/// </summary>
[ExecuteAlways]
[DisallowMultipleComponent]
public class ObjectPlacementTrashBin : MonoBehaviour
{
    void OnEnable()
    {
        EnsureBuilt();
    }

    public void EnsureBuilt()
    {
        if (gameObject.name != ObjectPlacementTrashBinFactory.ObjectName)
            gameObject.name = ObjectPlacementTrashBinFactory.ObjectName;
        ObjectPlacementTrashBinFactory.EnsureVisuals(transform);
    }

    public static Transform FindExisting()
    {
        GameObject named = GameObject.Find(ObjectPlacementTrashBinFactory.ObjectName);
        if (named != null)
            return named.transform;

        ObjectPlacementTrashBin bin = Object.FindAnyObjectByType<ObjectPlacementTrashBin>();
        if (bin != null)
            return bin.transform;

        GameObject legacy = GameObject.Find("Catch Box");
        return legacy != null ? legacy.transform : null;
    }

    public static Transform EnsureInScene(bool placeIfMissing)
    {
        Transform existing = FindExisting();
        if (existing != null)
        {
            ObjectPlacementTrashBin bin = existing.GetComponent<ObjectPlacementTrashBin>();
            if (bin == null)
                bin = existing.gameObject.AddComponent<ObjectPlacementTrashBin>();
            bin.EnsureBuilt();
            return existing;
        }

        if (!placeIfMissing)
            return null;

        GameObject created = ObjectPlacementTrashBinFactory.Create();
        created.transform.SetPositionAndRotation(
            ObjectPlacementTrashBinFactory.DefaultWorldPosition(),
            Quaternion.identity);
        return created.transform;
    }
}
