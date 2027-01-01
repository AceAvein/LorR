using UnityEngine;

/// <summary>
/// I-05: Dr. Rivera turns with a smooth yaw instead of snapping each placement.
/// Position can still change immediately; only rotation is eased.
/// </summary>
public class DrRiveraMotion : MonoBehaviour
{
    [SerializeField] float turnDegreesPerSecond = 220f;

    Quaternion targetRotation;
    bool hasTarget;

    public static DrRiveraMotion Ensure(Transform riveraRoot)
    {
        if (riveraRoot == null)
            return null;

        DrRiveraMotion motion = riveraRoot.GetComponent<DrRiveraMotion>();
        if (motion == null)
            motion = riveraRoot.gameObject.AddComponent<DrRiveraMotion>();
        return motion;
    }

    public static void Place(Transform riveraRoot, Vector3 position, Quaternion rotation)
    {
        if (riveraRoot == null)
            return;

        riveraRoot.position = position;
        DrRiveraMotion motion = Ensure(riveraRoot);
        if (motion != null)
            motion.TurnTo(rotation);
        else
            riveraRoot.rotation = rotation;
    }

    public void TurnTo(Quaternion rotation)
    {
        targetRotation = rotation;
        hasTarget = true;
    }

    void Awake()
    {
        targetRotation = transform.rotation;
        hasTarget = false;
    }

    void LateUpdate()
    {
        if (!hasTarget)
            return;

        transform.rotation = Quaternion.RotateTowards(
            transform.rotation,
            targetRotation,
            Mathf.Max(30f, turnDegreesPerSecond) * Time.deltaTime);

        if (Quaternion.Angle(transform.rotation, targetRotation) <= 0.35f)
        {
            transform.rotation = targetRotation;
            hasTarget = false;
        }
    }
}
