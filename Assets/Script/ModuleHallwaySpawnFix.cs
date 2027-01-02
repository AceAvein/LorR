using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Batch J: Object Placement, Pen Tracing, and Ball Drop scenes already have hallway
/// walls, door, and signage turned off. Runtime keeps that removal, then spawns the
/// user at the training stance with Dr. Rivera near the user.
/// Reaction Light keeps its hallway; only NPC pose and dialogue reach are corrected.
/// </summary>
[DefaultExecutionOrder(-600)]
[DisallowMultipleComponent]
public class ModuleHallwaySpawnFix : MonoBehaviour
{
    public const string RiveraName = "Dr. Rivera";
    public const string DialogueCircleName = "Dialogue circle";
    public const string SpawnMarkerName = "PlayerSpawnMarker";

    const float NpcForward = 1.28f;
    const float NpcSide = 0.48f;
    const float PadTowardUser = 0.72f;

    static ModuleHallwaySpawnFix active;
    static string authoredRiveraScene;
    static Vector3 authoredRiveraPos;
    static Quaternion authoredRiveraRot;
    static bool authoredRiveraCached;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoStart()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        TryCreate(SceneManager.GetActiveScene());
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (authoredRiveraCached && authoredRiveraScene != scene.name)
            authoredRiveraCached = false;
        TryCreate(scene);
    }

    static void TryCreate(Scene scene)
    {
        if (!scene.IsValid() || !ModuleScenes.IsPlayModule(scene.name))
            return;
        if (active != null)
            return;

        GameObject host = new GameObject("ModuleHallwaySpawnFix");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<ModuleHallwaySpawnFix>();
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
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !ModuleScenes.IsPlayModule(scene.name))
            return;

        if (authoredRiveraCached && authoredRiveraScene != scene.name)
            authoredRiveraCached = false;
        CacheAuthoredRiveraPose(scene.name);

        bool keepHallway = ModuleScenes.IsReactionLight(scene.name);
        if (!keepHallway)
            HideHallwayKeepFloorAndLights();

        Vector3 spawn;
        Vector3 look;
        if (!TryResolveTrainingPose(scene.name, out spawn, out look))
            return;

        PlaceSpawnMarker(spawn, look);
        SnapUser(spawn, look);
        if (ModuleScenes.IsColorSort(scene.name)
            && ModuleScenes.IsGuided(scene.name)
            && !LorRDevSettings.SkipCutscenesAndDialogue)
            RestoreAuthoredRiveraPose();
        else
            PlaceNpcNearUser(spawn, look);
    }

    public static bool HallwayShouldStay(string sceneName)
    {
        return ModuleScenes.IsReactionLight(sceneName);
    }

    public static bool TryGetAuthoredRiveraPose(out Vector3 pos, out Quaternion rot)
    {
        pos = authoredRiveraPos;
        rot = authoredRiveraRot;
        if (!authoredRiveraCached)
            return false;
        string sceneName = SceneManager.GetActiveScene().name;
        return sceneName == authoredRiveraScene;
    }

    public static void RestoreAuthoredRiveraPose()
    {
        Vector3 pos;
        Quaternion rot;
        if (!TryGetAuthoredRiveraPose(out pos, out rot))
            return;

        Transform rivera = FindNamed(RiveraName);
        if (rivera == null)
            return;

        rivera.SetPositionAndRotation(pos, rot);
        DrRiveraMotion motion = rivera.GetComponent<DrRiveraMotion>();
        if (motion != null)
            motion.TurnTo(rot);
    }

    public static void PlaceNpcNearUserNow()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !ModuleScenes.IsPlayModule(scene.name))
            return;

        Vector3 spawn;
        Vector3 look;
        if (!TryResolveTrainingPose(scene.name, out spawn, out look))
            return;

        PlaceNpcNearUser(spawn, look);
    }

    static void CacheAuthoredRiveraPose(string sceneName)
    {
        if (authoredRiveraCached && authoredRiveraScene == sceneName)
            return;

        Transform rivera = FindNamed(RiveraName);
        if (rivera == null)
            return;

        authoredRiveraPos = rivera.position;
        authoredRiveraRot = rivera.rotation;
        authoredRiveraScene = sceneName;
        authoredRiveraCached = true;
    }

    static void HideHallwayKeepFloorAndLights()
    {
        GameObject hallway = GameObject.Find("Hallway");
        if (hallway != null)
        {
            Transform root = hallway.transform;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);
                if (child == null)
                    continue;
                if (KeepHallwayChild(child.name))
                    continue;
                child.gameObject.SetActive(false);
            }
        }

        SetNamedActive("EntranceDoor", false);
        SetNamedActive("ModuleSignage", false);

        Transform marker = FindNamed(SpawnMarkerName);
        if (marker != null)
        {
            Transform disc = marker.Find("SpawnDisc");
            if (disc != null)
                disc.gameObject.SetActive(false);
        }
    }

    static bool KeepHallwayChild(string name)
    {
        if (string.IsNullOrEmpty(name))
            return false;
        if (name == "HallFloor" || name == "HallCeiling" || name == "HallAmbientFill" || name == SpawnMarkerName)
            return true;
        return name.StartsWith("HallLight") || name.StartsWith("HallLamp") || name.StartsWith("HallCeiling");
    }

    static bool TryResolveTrainingPose(string sceneName, out Vector3 spawn, out Vector3 look)
    {
        spawn = Vector3.zero;
        look = Vector3.forward;

        if (ModuleScenes.IsColorSort(sceneName))
            return TryColorSortPose(out spawn, out look);
        if (ModuleScenes.IsPenTrace(sceneName))
            return TryPenTracePose(out spawn, out look);
        if (ModuleScenes.IsBallDrop(sceneName))
            return TryBallDropPose(out spawn, out look);
        if (ModuleScenes.IsReactionLight(sceneName))
            return TryReactionLightPose(out spawn, out look);
        return false;
    }

    static bool TryColorSortPose(out Vector3 spawn, out Vector3 look)
    {
        spawn = Vector3.zero;
        look = Vector3.forward;

        ObjectPlacementStation station = Object.FindFirstObjectByType<ObjectPlacementStation>(FindObjectsInactive.Exclude);
        Transform conveyor = null;
        if (station != null)
            conveyor = station.ItemBelt != null ? station.ItemBelt : station.conveyor;
        if (conveyor == null)
            conveyor = FindNamed("Conveyor");

        Transform start = station != null ? station.startButton : null;
        if (start == null)
            start = FindNamed("StartConveyorButton");

        Vector3 focus = conveyor != null
            ? conveyor.position
            : (station != null ? station.transform.position : Vector3.zero);
        if (conveyor == null && station == null)
            return false;

        if (start != null)
            spawn = start.position;
        else if (conveyor != null)
            spawn = conveyor.position - Flat(conveyor.forward) * 1.25f;
        else
            spawn = station.transform.position + Vector3.back * 1.25f;

        spawn.y = 0f;
        look = Flat(focus - spawn);
        if (look.sqrMagnitude < 0.001f)
            look = Vector3.forward;
        return true;
    }

    static bool TryPenTracePose(out Vector3 spawn, out Vector3 look)
    {
        spawn = Vector3.zero;
        look = Vector3.forward;

        Transform desk = FindNamed("TraceDesk Easy");
        if (desk == null)
            desk = FindNamed("PenSelectStation");
        if (desk == null)
            return false;

        spawn = desk.position + Vector3.back * 1.2f;
        spawn.y = 0f;
        look = Flat(desk.position - spawn);
        if (look.sqrMagnitude < 0.001f)
            look = Vector3.forward;
        return true;
    }

    static bool TryBallDropPose(out Vector3 spawn, out Vector3 look)
    {
        spawn = Vector3.zero;
        look = Vector3.forward;

        Transform stance = FindNamed(BallDropWalk.StanceMarkerName);
        Transform arc = FindNamed("BallDropOverheadArc");
        if (stance != null)
            spawn = stance.position;
        else if (arc != null)
            spawn = arc.position + Vector3.back * 0.4f;
        else
            return false;

        spawn.y = 0f;
        Vector3 focus = arc != null ? arc.position : spawn + Vector3.forward;
        look = Flat(focus - spawn);
        if (look.sqrMagnitude < 0.001f)
            look = Vector3.forward;
        return true;
    }

    static bool TryReactionLightPose(out Vector3 spawn, out Vector3 look)
    {
        spawn = Vector3.zero;
        look = Vector3.forward;

        Transform marker = FindNamed(SpawnMarkerName);
        Transform console = FindNamed("ReactionLightGeneratorConsole");
        if (marker != null)
            spawn = marker.position;
        else
        {
            XROrigin origin = Object.FindFirstObjectByType<XROrigin>(FindObjectsInactive.Exclude);
            if (origin == null)
                return false;
            Transform originTransform = origin.Origin != null ? origin.Origin.transform : origin.transform;
            spawn = originTransform.position;
        }

        spawn.y = 0f;
        if (console != null)
            look = Flat(console.position - spawn);
        else if (marker != null)
            look = Flat(marker.forward);
        if (look.sqrMagnitude < 0.001f)
            look = Vector3.forward;
        return true;
    }

    static void PlaceSpawnMarker(Vector3 spawn, Vector3 look)
    {
        Transform marker = FindNamed(SpawnMarkerName);
        if (marker == null)
            return;

        if (marker.parent != null)
            marker.SetParent(null, true);
        marker.SetPositionAndRotation(spawn, Quaternion.LookRotation(look.normalized, Vector3.up));
    }

    static void SnapUser(Vector3 spawn, Vector3 look)
    {
        XROrigin origin = Object.FindFirstObjectByType<XROrigin>(FindObjectsInactive.Exclude);
        if (origin == null)
            return;

        Transform originTransform = origin.Origin != null ? origin.Origin.transform : origin.transform;
        CharacterController character = originTransform.GetComponent<CharacterController>();
        if (character == null)
            character = origin.GetComponent<CharacterController>();
        if (character == null)
            character = origin.GetComponentInChildren<CharacterController>();

        bool hadCharacter = character != null && character.enabled;
        if (hadCharacter)
            character.enabled = false;

        Vector3 pos = spawn;
        pos.y = originTransform.position.y;
        originTransform.SetPositionAndRotation(pos, Quaternion.LookRotation(look.normalized, Vector3.up));

        if (hadCharacter)
            character.enabled = true;
    }

    static void PlaceNpcNearUser(Vector3 spawn, Vector3 look)
    {
        Transform rivera = FindNamed(RiveraName);
        if (rivera == null)
            return;

        Vector3 forward = look.sqrMagnitude > 0.001f ? look.normalized : Vector3.forward;
        Vector3 side = Vector3.Cross(Vector3.up, forward).normalized;
        Vector3 stand = spawn + forward * NpcForward + side * NpcSide;
        stand.y = rivera.position.y;

        Vector3 face = spawn - stand;
        face.y = 0f;
        if (face.sqrMagnitude < 0.001f)
            face = -forward;
        DrRiveraMotion.Place(rivera, stand, Quaternion.LookRotation(face.normalized, Vector3.up));

        Transform pad = FindNamed(DialogueCircleName);
        if (pad == null)
            return;

        Vector3 padPos = stand - forward * PadTowardUser;
        padPos.y = pad.position.y;
        pad.position = padPos;
    }

    static Vector3 Flat(Vector3 value)
    {
        value.y = 0f;
        return value;
    }

    static void SetNamedActive(string name, bool activeState)
    {
        Transform found = FindNamed(name);
        if (found != null)
            found.gameObject.SetActive(activeState);
    }

    static Transform FindNamed(string name)
    {
        GameObject go = GameObject.Find(name);
        return go != null ? go.transform : null;
    }
}
