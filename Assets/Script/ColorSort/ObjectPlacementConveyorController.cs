using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Index-finger poke on Btn_Start_World → press anim → front item belt runs.
/// Front BeltSurface UV + FlowMarks pause together when the item queue is full.
/// Left / box belt stays off until SetLeftBeltActive (sorted boxes seated).
/// </summary>
[DisallowMultipleComponent]
public class ObjectPlacementConveyorController : MonoBehaviour
{
    [Header("Motion")]
    public float beltScrollSpeed = 0.17f;
    public float flowMarkSpeed = 0.10f;
    public float pokeRadius = 0.055f;
    [Tooltip("Evenly spaced marks generated from a single FlowMark template per belt.")]
    public int flowMarkCount = 6;

    [Header("Button")]
    public float buttonPressDepth = 0.028f;
    public float buttonPressSeconds = 0.07f;
    public float buttonReleaseSeconds = 0.14f;

    [Header("Audio")]
    public float motorVolume = 0.28f;
    public float clickVolume = 0.55f;

    ObjectPlacementStation station;
    ObjectPlacementPhaseIRound phaseRound;
    Transform button;
    Vector3 buttonRestLocal;
    bool pressing;
    bool running;
    /// <summary>Left / box belt stays off until a sorted box is seated on it.</summary>
    bool leftBeltActive;
    bool tipWasInsideLeft;
    bool tipWasInsideRight;

    readonly List<BeltRig> belts = new List<BeltRig>();
    AudioSource motorSource;
    AudioSource clickSource;
    Coroutine pressRoutine;
    static Texture2D sharedStripeTex;

    sealed class BeltRig
    {
        public string name;
        public Material beltMat;
        public readonly List<Transform> flowMarks = new List<Transform>();
        public float uvOffset;
        public float markMinX;
        public float markMaxX;
        public float direction = 1f;
    }

    void Awake()
    {
        station = GetComponent<ObjectPlacementStation>();
        CacheRigs();
        WireButton();
        EnsureAudio();
    }

    void OnDisable()
    {
        StopMotor();
    }

    void Update()
    {
        PollIndexFingerPoke();

        if (!running)
            return;

        if (phaseRound == null)
            phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();
        bool pauseItemBelt = phaseRound != null && phaseRound.ItemBeltMotionPaused;

        float dt = Time.deltaTime;
        for (int i = 0; i < belts.Count; i++)
        {
            BeltRig rig = belts[i];
            bool itemBelt = IsItemBelt(rig);
            // Front FlowMarks + BeltSurface both stop when the item queue is full.
            if (itemBelt && pauseItemBelt)
                continue;
            // Left belt is idle until boxes are placed.
            if (!itemBelt && !leftBeltActive)
                continue;
            TickBelt(rig, dt);
        }
    }

    static bool IsItemBelt(BeltRig rig)
    {
        if (rig == null || string.IsNullOrEmpty(rig.name))
            return true;
        // Left-named belt carries sorted boxes; front (Conveyor) carries items.
        return rig.name.IndexOf("Left", System.StringComparison.OrdinalIgnoreCase) < 0;
    }

    void CacheRigs()
    {
        belts.Clear();

        Transform front = station != null ? station.conveyor : null;
        Transform left = station != null ? station.conveyorLeft : null;
        if (front == null)
            front = transform.Find("Conveyor");
        if (left == null)
            left = transform.Find("ConveyorLeft");

        // Front belt FlowMarks → left (-X). ConveyorLeft → into ExitTunnel (-X default).
        if (front != null)
            belts.Add(BuildRig(front, station != null ? station.beltSurface : null, -1f));
        if (left != null)
            belts.Add(BuildRig(left, station != null ? station.beltSurfaceLeft : null, -1f));
    }

    BeltRig BuildRig(Transform root, Transform beltSurfaceOverride, float direction)
    {
        BeltRig rig = new BeltRig();
        rig.name = root.name;
        rig.direction = direction;

        Transform beltTf = beltSurfaceOverride;
        if (beltTf == null)
            beltTf = root.Find("BeltSurface");

        if (beltTf != null)
        {
            Renderer beltRenderer = beltTf.GetComponent<Renderer>();
            if (beltRenderer != null)
            {
                // Per-belt instance so left UV scroll cannot keep moving the front BeltSurface
                // while FlowMarks are paused (sharedMaterial was cross-driving both belts).
                rig.beltMat = Application.isPlaying
                    ? beltRenderer.material
                    : beltRenderer.sharedMaterial;
                ApplyStripeTexture(rig.beltMat);
            }

            // Straight path along full BeltSurface local X (supports lengthened belts).
            float half = Mathf.Abs(beltTf.localScale.x) * 0.5f;
            float center = beltTf.localPosition.x;
            float pad = 0.05f;
            rig.markMinX = center - half + pad;
            rig.markMaxX = center + half - pad;
            if (rig.markMaxX < rig.markMinX)
            {
                float swap = rig.markMinX;
                rig.markMinX = rig.markMaxX;
                rig.markMaxX = swap;
            }
        }
        else
        {
            rig.markMinX = -0.85f;
            rig.markMaxX = 0.55f;
        }

        BuildEvenFlowMarks(rig, root, beltTf);
        return rig;
    }

    /// <summary>
    /// Uses one FlowMark template; hides extras; spawns evenly spaced clones on a straight belt path.
    /// Keep a single FlowMark (e.g. FlowMark_0) under each conveyor — code generates the rest.
    /// </summary>
    void BuildEvenFlowMarks(BeltRig rig, Transform root, Transform beltTf)
    {
        Transform template = null;
        List<Transform> existing = new List<Transform>();
        Transform[] children = root.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            Transform child = children[i];
            if (child == root)
                continue;
            if (!child.name.StartsWith("FlowMark"))
                continue;
            existing.Add(child);
            if (child.name == "FlowMark_0" || child.name == "FlowMark")
                template = child;
        }

        if (template == null && existing.Count > 0)
            template = existing[0];

        // Clear prior generated marks from a previous play session / domain reload.
        for (int i = 0; i < existing.Count; i++)
        {
            Transform mark = existing[i];
            if (mark == null)
                continue;
            if (mark.name.StartsWith("FlowMark_Gen_"))
            {
                Destroy(mark.gameObject);
                continue;
            }

            if (mark != template)
                mark.gameObject.SetActive(false);
        }

        if (template == null)
            return;

        // Cap mark count — runaway Instantiate + wrap loops can TDR the GPU.
        int count = Mathf.Clamp(flowMarkCount, 1, 12);
        float y = template.localPosition.y;
        float z = template.localPosition.z;
        if (beltTf != null)
        {
            // Straight centerline on top of the belt.
            y = beltTf.localPosition.y + Mathf.Abs(beltTf.localScale.y) * 0.5f + 0.012f;
            z = beltTf.localPosition.z;
        }

        Vector3 templateScale = template.localScale;
        Quaternion templateRot = template.localRotation;

        for (int i = 0; i < count; i++)
        {
            float t = count == 1 ? 0.5f : i / (float)(count - 1);
            float x = Mathf.Lerp(rig.markMinX, rig.markMaxX, t);

            GameObject clone = Instantiate(template.gameObject, root, false);
            clone.name = "FlowMark_Gen_" + i;
            clone.SetActive(true);
            // Strip nested FlowMarks so clones never recurse into more marks.
            Transform[] nested = clone.GetComponentsInChildren<Transform>(true);
            for (int n = nested.Length - 1; n >= 0; n--)
            {
                if (nested[n] == null || nested[n] == clone.transform)
                    continue;
                if (nested[n].name.StartsWith("FlowMark"))
                    Destroy(nested[n].gameObject);
            }

            clone.transform.localPosition = new Vector3(x, y, z);
            clone.transform.localRotation = templateRot;
            clone.transform.localScale = templateScale;
            rig.flowMarks.Add(clone.transform);
        }

        template.gameObject.SetActive(false);
    }

    static void ApplyStripeTexture(Material mat)
    {
        if (mat == null)
            return;

        if (sharedStripeTex == null)
        {
            sharedStripeTex = new Texture2D(64, 8, TextureFormat.RGBA32, false);
            sharedStripeTex.wrapMode = TextureWrapMode.Repeat;
            sharedStripeTex.filterMode = FilterMode.Bilinear;
            for (int x = 0; x < 64; x++)
            {
                bool dark = ((x / 8) % 2) == 0;
                Color c = dark ? new Color(0.08f, 0.08f, 0.09f) : new Color(0.18f, 0.18f, 0.2f);
                for (int y = 0; y < 8; y++)
                    sharedStripeTex.SetPixel(x, y, c);
            }

            sharedStripeTex.Apply(false, false);
        }

        mat.mainTexture = sharedStripeTex;
        mat.mainTextureScale = new Vector2(4f, 1f);
        if (mat.HasProperty("_BaseMap"))
        {
            mat.SetTexture("_BaseMap", sharedStripeTex);
            mat.SetTextureScale("_BaseMap", new Vector2(4f, 1f));
        }

        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", Color.white);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", Color.white);
    }

    void WireButton()
    {
        if (station != null && station.startButton != null)
            button = station.startButton.Find("Btn_Start_World");

        if (button == null)
        {
            Transform startRoot = transform.Find("StartConveyorButton");
            if (startRoot != null)
                button = startRoot.Find("Btn_Start_World");
        }

        if (button == null)
        {
            Transform[] all = GetComponentsInChildren<Transform>(true);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == "Btn_Start_World")
                {
                    button = all[i];
                    break;
                }
            }
        }

        if (button == null)
            return;

        buttonRestLocal = button.localPosition;

        // Visual collider only — poke uses index tip distance, not grab select.
        Collider col = button.GetComponent<Collider>();
        if (col == null)
        {
            CapsuleCollider capsule = button.gameObject.AddComponent<CapsuleCollider>();
            capsule.radius = 0.55f;
            capsule.height = 1.2f;
            capsule.direction = 1;
        }

        // Strip grab/select interactable so VR grip cannot "grab" the button.
        var simple = button.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRSimpleInteractable>();
        if (simple != null)
            Destroy(simple);

        var grab = button.GetComponent<UnityEngine.XR.Interaction.Toolkit.Interactables.XRGrabInteractable>();
        if (grab != null)
            Destroy(grab);

        ObjectPlacementStartButtonProxy proxy = button.GetComponent<ObjectPlacementStartButtonProxy>();
        if (proxy == null)
            proxy = button.gameObject.AddComponent<ObjectPlacementStartButtonProxy>();
        proxy.Bind(this);
    }

    void EnsureAudio()
    {
        // Mostly 2D so motor is always audible in headset / editor.
        motorSource = gameObject.AddComponent<AudioSource>();
        motorSource.playOnAwake = false;
        motorSource.loop = true;
        motorSource.spatialBlend = 0.15f;
        motorSource.rolloffMode = AudioRolloffMode.Linear;
        motorSource.minDistance = 1f;
        motorSource.maxDistance = 20f;
        motorSource.priority = 64;
        motorSource.volume = motorVolume;
        motorSource.clip = ObjectPlacementConveyorSounds.MotorLoop();
        motorSource.dopplerLevel = 0f;

        clickSource = gameObject.AddComponent<AudioSource>();
        clickSource.playOnAwake = false;
        clickSource.loop = false;
        clickSource.spatialBlend = 0.1f;
        clickSource.priority = 32;
        clickSource.volume = clickVolume;
        clickSource.dopplerLevel = 0f;
    }

    void PollIndexFingerPoke()
    {
        if (pressing || button == null)
            return;

        tipWasInsideRight = CheckTipEdge(FindIndexTip(true), tipWasInsideRight);
        tipWasInsideLeft = CheckTipEdge(FindIndexTip(false), tipWasInsideLeft);
    }

    bool CheckTipEdge(Transform tip, bool wasInside)
    {
        if (tip == null)
            return false;

        float dist = Vector3.Distance(tip.position, button.position);
        bool inside = dist <= pokeRadius;
        if (inside && !wasInside)
            TryPress();
        return inside;
    }

    static Transform FindIndexTip(bool rightHand)
    {
        Transform controller = PlayerHands.WritingController(rightHand);
        if (controller == null)
        {
            string want = rightHand ? "Right Controller" : "Left Controller";
            Transform[] all = FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            for (int i = 0; i < all.Length; i++)
            {
                if (all[i].name == want)
                {
                    controller = all[i];
                    break;
                }
            }
        }

        if (controller == null)
            return null;

        Transform tip = null;
        Transform[] children = controller.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            string n = children[i].name;
            if (n.Contains("index3") || n.Contains("Index Distal") || n.Contains("INDEX_DISTAL"))
                tip = children[i];
        }

        return tip != null ? tip : controller;
    }

    public void TryPress()
    {
        if (pressing)
            return;

        if (!CanAcceptPoke())
            return;

        if (pressRoutine != null)
            StopCoroutine(pressRoutine);
        pressRoutine = StartCoroutine(PressRoutine());
    }

    bool CanAcceptPoke()
    {
        if (!ObjectPlacementGuidedMode.IsActive)
            return true;

        if (phaseRound == null)
            phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();

        // Guided: only while awaiting Start step — never start Simulation practice.
        if (phaseRound != null && phaseRound.GuidedAwaitingStartButton)
            return true;

        ObjectPlacementGuidedLesson lesson = ObjectPlacementGuidedLesson.Instance;
        if (lesson == null)
            lesson = Object.FindAnyObjectByType<ObjectPlacementGuidedLesson>();

        // Lesson auto-boots; ignore stray Start presses while teaching / after Results.
        if (lesson != null && (lesson.IsRunning || !lesson.IsComplete))
            return false;

        return false;
    }

    IEnumerator PressRoutine()
    {
        pressing = true;

        if (clickSource != null)
        {
            clickSource.spatialBlend = 0.1f;
            clickSource.PlayOneShot(ObjectPlacementConveyorSounds.ButtonClick(), clickVolume);
        }

        if (button != null)
        {
            Vector3 down = buttonRestLocal + Vector3.down * buttonPressDepth;
            float t = 0f;
            while (t < buttonPressSeconds)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, buttonPressSeconds));
                button.localPosition = Vector3.Lerp(buttonRestLocal, down, u);
                yield return null;
            }

            button.localPosition = down;
            t = 0f;
            while (t < buttonReleaseSeconds)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / Mathf.Max(0.01f, buttonReleaseSeconds));
                float e = 1f - (1f - u) * (1f - u);
                button.localPosition = Vector3.Lerp(down, buttonRestLocal, e);
                yield return null;
            }

            button.localPosition = buttonRestLocal;
        }

        if (ObjectPlacementGuidedMode.IsActive)
        {
            if (phaseRound == null)
                phaseRound = Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>();
            if (phaseRound != null && phaseRound.GuidedConsumeStartButtonPress())
            {
                // Belt already started inside consume.
                pressing = false;
                pressRoutine = null;
                yield break;
            }

            pressing = false;
            pressRoutine = null;
            yield break;
        }

        StartConveyors();
        pressing = false;
        pressRoutine = null;
    }

    public bool IsRunning => running;

    public bool IsLeftBeltActive => leftBeltActive;

    public float BeltFlowSpeed => flowMarkSpeed;

    public void StartConveyors()
    {
        // Front / item belt only — left stays off until SetLeftBeltActive(true).
        if (!running)
        {
            running = true;
            if (motorSource != null)
            {
                motorSource.clip = ObjectPlacementConveyorSounds.MotorLoop();
                motorSource.volume = motorVolume;
                motorSource.spatialBlend = 0.15f;
                if (!motorSource.isPlaying)
                    motorSource.Play();
            }

            // Screen text is owned by ObjectPlacementPhaseIRound during training.
            if (station != null && Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>() == null)
                station.SetScreenText("CONVEYOR ON");
        }

        leftBeltActive = false;
    }

    /// <summary>Turn on ConveyorLeft motion (FlowMarks + BeltSurface) when boxes are loaded.</summary>
    public void SetLeftBeltActive(bool active)
    {
        if (!active)
        {
            leftBeltActive = false;
            return;
        }

        // Arm the controller without resetting left (StartConveyors forces left off).
        if (!running)
        {
            running = true;
            if (motorSource != null)
            {
                motorSource.clip = ObjectPlacementConveyorSounds.MotorLoop();
                motorSource.volume = motorVolume;
                motorSource.spatialBlend = 0.15f;
                if (!motorSource.isPlaying)
                    motorSource.Play();
            }
        }

        leftBeltActive = true;
    }

    public void StopConveyors()
    {
        running = false;
        leftBeltActive = false;
        StopMotor();
        if (station != null && Object.FindAnyObjectByType<ObjectPlacementPhaseIRound>() == null)
            station.SetScreenText("READY!");
    }

    /// <summary>Cutscene override for left / box belt FlowMarks + BeltSurface scroll.</summary>
    public void SetLeftBeltDirection(float direction)
    {
        float dir = Mathf.Sign(direction);
        if (Mathf.Approximately(dir, 0f))
            dir = 1f;
        for (int i = 0; i < belts.Count; i++)
        {
            if (!IsItemBelt(belts[i]))
                belts[i].direction = dir;
        }
    }

    /// <summary>Restore gameplay left belt direction (default -X / -1).</summary>
    public void ResetLeftBeltDirection()
    {
        SetLeftBeltDirection(-1f);
    }

    void StopMotor()
    {
        if (motorSource != null && motorSource.isPlaying)
            motorSource.Stop();
    }

    void TickBelt(BeltRig rig, float dt)
    {
        if (rig == null)
            return;

        float dir = Mathf.Sign(rig.direction);
        if (Mathf.Approximately(dir, 0f))
            dir = 1f;

        if (rig.beltMat != null)
        {
            // Keep BeltSurface UV scroll in the same signed direction as FlowMarks.
            // (Per-belt material instance — do not negate front UV or it looks reversed.)
            float uvDir = dir;
            rig.uvOffset += beltScrollSpeed * dt * uvDir;
            if (rig.uvOffset > 20f)
                rig.uvOffset -= 20f;
            if (rig.uvOffset < -20f)
                rig.uvOffset += 20f;

            Vector2 offset = new Vector2(rig.uvOffset, 0f);
            if (rig.beltMat.HasProperty("_BaseMap"))
                rig.beltMat.SetTextureOffset("_BaseMap", offset);
            if (rig.beltMat.HasProperty("_MainTex"))
                rig.beltMat.SetTextureOffset("_MainTex", offset);
            rig.beltMat.mainTextureOffset = offset;
        }

        float span = rig.markMaxX - rig.markMinX;
        if (span < 0.05f || float.IsNaN(span) || float.IsInfinity(span) || rig.flowMarks.Count == 0)
            return;

        for (int i = 0; i < rig.flowMarks.Count; i++)
        {
            Transform mark = rig.flowMarks[i];
            if (mark == null)
                continue;

            Vector3 p = mark.localPosition;
            p.x += flowMarkSpeed * dt * dir;

            // Modulo wrap — never unbounded while-loops (those can TDR the GPU).
            if (dir > 0f)
            {
                if (p.x > rig.markMaxX)
                    p.x = rig.markMinX + Mathf.Repeat(p.x - rig.markMinX, span);
            }
            else
            {
                if (p.x < rig.markMinX)
                    p.x = rig.markMaxX - Mathf.Repeat(rig.markMaxX - p.x, span);
            }

            if (float.IsNaN(p.x) || float.IsInfinity(p.x))
                p.x = Mathf.Lerp(rig.markMinX, rig.markMaxX, 0.5f);

            mark.localPosition = p;
        }
    }
}

/// <summary>
/// Editor click fallback on Btn_Start_World. VR uses index-finger tip poke on the controller.
/// </summary>
public class ObjectPlacementStartButtonProxy : MonoBehaviour
{
    ObjectPlacementConveyorController owner;

    public void Bind(ObjectPlacementConveyorController controller)
    {
        owner = controller;
    }

    void OnMouseDown()
    {
        if (owner != null)
            owner.TryPress();
    }
}
