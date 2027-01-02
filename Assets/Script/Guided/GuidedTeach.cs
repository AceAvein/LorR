using System.Collections;
using Unity.XR.CoreUtils;
using UnityEngine;

/// <summary>
/// Shared Guided teaching: wait until the user approaches and the non-dominant
/// hand is near the current object, then highlight that object.
/// </summary>
public static class GuidedTeach
{
    public const float ApproachRadius = 1.35f;
    public const float HandNearRadius = 0.45f;

    public static Transform NonDominantHand()
    {
        bool ndhLeft = ProfileManager.IsNonDominantLeft();
        return PlayerHands.WritingController(!ndhLeft);
    }

    public static Transform FindNamed(params string[] names)
    {
        if (names == null)
            return null;

        for (int n = 0; n < names.Length; n++)
        {
            if (string.IsNullOrEmpty(names[n]))
                continue;

            GameObject go = GameObject.Find(names[n]);
            if (go != null)
                return go.transform;
        }

        Transform[] all = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int n = 0; n < names.Length; n++)
        {
            if (string.IsNullOrEmpty(names[n]))
                continue;

            for (int i = 0; i < all.Length; i++)
            {
                if (all[i] != null && all[i].name == names[n])
                    return all[i];
            }
        }

        return null;
    }

    public static Transform FindStartButton()
    {
        Transform start = FindNamed("Btn_Start_World", "StartConveyorButton", "StartButton", "Btn_Start");
        if (start != null)
            return start;

        return ReactionLightRound.FindStartButtonTransform();
    }

    public static Transform FindPenStation()
    {
        Transform station = FindNamed("PenSelectStation", "Pen Select Station");
        if (station != null)
            return station;

        PenSelect select = Object.FindFirstObjectByType<PenSelect>(FindObjectsInactive.Include);
        return select != null ? select.transform : null;
    }

    public static Transform FindReactionBoard()
    {
        ReactionLightBoard board = Object.FindFirstObjectByType<ReactionLightBoard>(FindObjectsInactive.Include);
        if (board != null)
            return board.transform;

        return FindNamed("ReactionLightBoard", "Console", "LightBoard");
    }

    public static Vector3 TargetPoint(Transform target)
    {
        if (target == null)
            return Vector3.zero;

        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer != null)
            return renderer.bounds.center;

        Renderer child = target.GetComponentInChildren<Renderer>();
        if (child != null)
            return child.bounds.center;

        return target.position;
    }

    public static bool PlayerNear(Transform target)
    {
        if (target == null)
            return true;

        Vector3 point = TargetPoint(target);
        Vector3 feet = PlayerFeet();
        float feetDist = HorizontalDistance(feet, point);
        Camera cam = Camera.main;
        float camDist = cam != null ? Vector3.Distance(cam.transform.position, point) : feetDist;
        return Mathf.Min(feetDist, camDist) <= ApproachRadius;
    }

    public static bool HandNear(Transform target)
    {
        if (target == null)
            return true;

        Transform hand = NonDominantHand();
        if (hand == null)
            return true;

        return Vector3.Distance(hand.position, TargetPoint(target)) <= HandNearRadius;
    }

    public static bool Ready(Transform target)
    {
        return PlayerNear(target) && HandNear(target);
    }

    public static IEnumerator WaitUntilReady(Transform target)
    {
        if (target == null)
            yield break;

        while (!Ready(target))
            yield return null;
    }

    public static void Highlight(Transform target)
    {
        GuidedPointer.ClearAll();
        if (target != null)
            GuidedPointer.FollowMesh(target, "");
    }

    public static void Highlight(Transform first, Transform second)
    {
        GuidedPointer.ClearAll();
        if (first != null)
            GuidedPointer.FollowMesh(first, "");
        if (second != null)
            GuidedPointer.FollowMesh(second, "");
    }

    public static void HighlightHand()
    {
        Highlight(NonDominantHand());
    }

    public static void Clear()
    {
        GuidedPointer.ClearAll();
    }

    static Vector3 PlayerFeet()
    {
        XROrigin xr = Object.FindFirstObjectByType<XROrigin>();
        if (xr != null)
        {
            Transform origin = xr.Origin != null ? xr.Origin.transform : xr.transform;
            if (xr.Camera != null)
            {
                Vector3 p = xr.Camera.transform.position;
                p.y = origin.position.y;
                return p;
            }

            return origin.position;
        }

        Camera cam = Camera.main;
        return cam != null ? cam.transform.position : Vector3.zero;
    }

    static float HorizontalDistance(Vector3 a, Vector3 b)
    {
        a.y = 0f;
        b.y = 0f;
        return Vector3.Distance(a, b);
    }
}
