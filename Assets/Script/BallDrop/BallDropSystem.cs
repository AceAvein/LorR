using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class BallDropSystem : MonoBehaviour
{
    public Transform transformAbove;
    public float targetDiameter = 0.15f;

    /// <summary>Active phase ball count (dynamic). Prefer CurrentBallTotal.</summary>
    public static int BallTotal => CurrentBallTotal;

    public static int CurrentBallTotal { get; set; } = 30;

    readonly List<GameObject> ballTemplates = new List<GameObject>();
    BallAssignController assign;
    Transform[] spawnPoints;
    BallDropPhaseSettings settings;
    int activePhase = 1;
    int spawnedBalls;
    bool spawning;
    Coroutine spawnLoop;
    public int ActivePhase => activePhase;
    public BallDropPhaseSettings Settings => settings;

    public void Begin(BallAssignController assignController, IList<GameObject> templates)
    {
        assign = assignController;
        ballTemplates.Clear();
        if (templates != null)
        {
            for (int i = 0; i < templates.Count; i++)
            {
                if (templates[i] != null)
                    ballTemplates.Add(templates[i]);
            }
        }

        activePhase = BallDropPhaseConfig.ActivePhase;
        settings = BallDropPhaseConfig.Get(activePhase);
        CurrentBallTotal = Mathf.Max(1, settings.totalBalls);
        BallDropControllerInput.EnsureBound();

        spawnedBalls = 0;
        spawning = ballTemplates.Count > 0;

        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        CacheSpawnPoints();

        if (spawnLoop != null)
            StopCoroutine(spawnLoop);

        spawnLoop = StartCoroutine(SpawnLoop());
    }

    public void StopSpawning()
    {
        spawning = false;
    }

    void OnDisable()
    {
        spawnLoop = null;
    }

    void OnEnable()
    {
        if (spawning && spawnedBalls < CurrentBallTotal && spawnLoop == null)
            spawnLoop = StartCoroutine(SpawnLoop());
    }

    void Start()
    {
        CacheSpawnPoints();
    }

    void CacheSpawnPoints()
    {
        if (transformAbove == null)
            return;

        List<Transform> found = new List<Transform>();
        for (int i = 0; i < transformAbove.childCount; i++)
        {
            Transform child = transformAbove.GetChild(i);
            if (child == null)
                continue;

            string n = child.name;
            if (n == "SpawnPoint" || n.StartsWith("SpawnPoint"))
            {
                found.Add(child);
                continue;
            }

            if (n.StartsWith("Hanger_"))
            {
                Transform nested = FindSpawnPointChild(child);
                found.Add(nested != null ? nested : child);
            }
        }

        if (found.Count == 0)
        {
            for (int i = 0; i < transformAbove.childCount; i++)
                found.Add(transformAbove.GetChild(i));
        }

        if (spawnPoints != null && spawnPoints.Length == found.Count)
        {
            bool same = true;
            for (int i = 0; i < found.Count; i++)
            {
                if (spawnPoints[i] != found[i])
                {
                    same = false;
                    break;
                }
            }

            if (same)
                return;
        }

        spawnPoints = found.ToArray();
    }

    static Transform FindSpawnPointChild(Transform hanger)
    {
        for (int i = 0; i < hanger.childCount; i++)
        {
            Transform c = hanger.GetChild(i);
            if (c != null && (c.name == "SpawnPoint" || c.name.StartsWith("SpawnPoint")))
                return c;
        }

        return hanger.childCount > 0 ? hanger.GetChild(0) : null;
    }

    IEnumerator SpawnLoop()
    {
        while (spawning && spawnedBalls < CurrentBallTotal)
        {
            float fallSpeed = Random.Range(settings.fallSpeedMin, settings.fallSpeedMax);
            float interval = Random.Range(settings.spawnIntervalMin, settings.spawnIntervalMax);
            SpawnBall(fallSpeed);

            float waited = 0f;
            while (waited < interval)
            {
                if (!GamePauseMenu.IsFrozen)
                    waited += Time.deltaTime;

                yield return null;
            }
        }
    }

    void SpawnBall(float fallSpeed)
    {
        if (!spawning || spawnPoints == null || spawnPoints.Length == 0 || ballTemplates.Count == 0)
            return;

        int setIndex = spawnedBalls / Mathf.Max(1, settings.trialsPerSet);
        int tier = Mathf.Clamp(setIndex, 0, 2);

        GameObject template = PickTemplate();
        if (template == null)
            return;

        if (assign != null)
            assign.ShowUpcomingBall(template);

        int randomPoint = Random.Range(0, spawnPoints.Length);
        bool forNdhLeft = ProfileManager.IsNonDominantLeft();
        if (BallDropRound.Instance != null)
            forNdhLeft = BallDropRound.Instance.nonDominantIsLeft;

        BallDropKind kind = BallDropPhaseConfig.ClassifyTemplateName(template.name);
        BallDropAction action = BallDropPhaseConfig.ActionFor(activePhase, kind, settings.useBallTypeRules);
        if (settings.useBallTypeRules && kind == BallDropKind.AnyCatch)
        {
            // Unmapped ball names: rotate catch / pinch / deflect.
            int rot = spawnedBalls % 3;
            if (rot == 1) action = BallDropAction.CatchTrigger;
            else if (rot == 2) action = BallDropAction.Deflect;
            else action = BallDropAction.CatchGrip;
        }

        SpawnWrapped(template, forNdhLeft, tier, spawnPoints[randomPoint].position, fallSpeed, action, kind);
        spawnedBalls++;

        if (BallDropRound.Instance != null)
            BallDropRound.Instance.BallSpawned(spawnedBalls, tier, action);

        if (spawnedBalls >= CurrentBallTotal)
            spawning = false;
    }

    GameObject PickTemplate()
    {
        if (!settings.useBallTypeRules)
            return ballTemplates[Random.Range(0, ballTemplates.Count)];

        // Prefer bible kinds when present: catch / baseball / football.
        BallDropKind want;
        int slot = spawnedBalls % 3;
        if (slot == 0) want = BallDropKind.VolleyballBasketball;
        else if (slot == 1) want = BallDropKind.Baseball;
        else want = BallDropKind.Football;

        List<GameObject> matches = new List<GameObject>();
        for (int i = 0; i < ballTemplates.Count; i++)
        {
            if (BallDropPhaseConfig.NameMatchesKind(ballTemplates[i].name, want))
                matches.Add(ballTemplates[i]);
        }

        if (matches.Count > 0)
            return matches[Random.Range(0, matches.Count)];

        return ballTemplates[Random.Range(0, ballTemplates.Count)];
    }

    public GameObject SpawnOne(GameObject template, bool forLeftHand, float fallSpeed)
    {
        if (template == null)
            return null;

        CacheSpawnPoints();
        Vector3 position = PickSpawnPosition();
        BallDropKind kind = BallDropPhaseConfig.ClassifyTemplateName(template.name);
        return SpawnWrapped(template, forLeftHand, 0, position, fallSpeed, BallDropAction.CatchGrip, kind);
    }

    /// <summary>Guided lesson: one ball of a specific kind/action (no spawn-loop counting).</summary>
    public GameObject SpawnTutorial(BallDropKind wantKind, BallDropAction action, float fallSpeed)
    {
        StopSpawning();
        if (assign == null)
            assign = Object.FindFirstObjectByType<BallAssignController>(FindObjectsInactive.Include);
        EnsureTemplatesFromScene();
        CacheSpawnPoints();
        if (transformAbove == null)
            ResolveTransformAbove();
        CacheSpawnPoints();

        GameObject template = FindTemplateForKind(wantKind);
        if (template == null && ballTemplates.Count > 0)
            template = ballTemplates[0];
        if (template == null)
        {
            Debug.LogWarning("[BallDrop] SpawnTutorial: no ball templates in scene.");
            return null;
        }

        bool forNdhLeft = ProfileManager.IsNonDominantLeft();
        if (BallDropRound.Instance != null)
            forNdhLeft = BallDropRound.Instance.nonDominantIsLeft;

        if (assign != null)
            assign.ShowUpcomingBall(template);

        BallDropKind kind = BallDropPhaseConfig.ClassifyTemplateName(template.name);
        if (wantKind != BallDropKind.AnyCatch)
            kind = wantKind;

        // Guided: drop near the player so the ball is visible and reachable.
        Vector3 position = PickTutorialSpawnPosition();
        float speed = Mathf.Clamp(fallSpeed, 0.45f, 1.35f);
        GameObject go = SpawnWrapped(template, forNdhLeft, 0, position, speed, action, kind);
        if (BallDropRound.Instance != null)
            BallDropRound.Instance.BallSpawned(1, 0, action);
        return go;
    }

    void ResolveTransformAbove()
    {
        if (transformAbove != null)
            return;
        GameObject arc = GameObject.Find("BallDropOverheadArc");
        if (arc != null)
            transformAbove = arc.transform;
    }

    Vector3 PickTutorialSpawnPosition()
    {
        CacheSpawnPoints();
        Camera view = Camera.main;
        Vector3 player = view != null ? view.transform.position : Vector3.zero;

        if (spawnPoints != null && spawnPoints.Length > 0)
        {
            // Prefer a hanger roughly in front of the player.
            int best = 0;
            float bestScore = float.MaxValue;
            for (int i = 0; i < spawnPoints.Length; i++)
            {
                if (spawnPoints[i] == null)
                    continue;
                Vector3 p = spawnPoints[i].position;
                float flat = Vector2.Distance(new Vector2(p.x, p.z), new Vector2(player.x, player.z));
                if (flat < bestScore)
                {
                    bestScore = flat;
                    best = i;
                }
            }

            Vector3 fromHanger = spawnPoints[best].position;
            // Keep hanger height; nudge XZ toward player if far.
            if (bestScore > 1.6f && view != null)
            {
                Vector3 ahead = player + view.transform.forward * 0.55f;
                ahead.y = fromHanger.y;
                return ahead;
            }

            return fromHanger;
        }

        if (view != null)
        {
            Vector3 ahead = player + view.transform.forward * 0.55f;
            ahead.y = player.y + 1.15f;
            return ahead;
        }

        return new Vector3(0f, 2.1f, 1.2f);
    }

    void EnsureTemplatesFromScene()
    {
        if (ballTemplates.Count > 0)
            return;

        if (assign == null)
            assign = Object.FindFirstObjectByType<BallAssignController>(FindObjectsInactive.Include);

        if (assign != null && assign.sportsBalls != null)
        {
            for (int i = 0; i < assign.sportsBalls.Length; i++)
            {
                if (assign.sportsBalls[i] != null && assign.sportsBalls[i].template != null)
                    ballTemplates.Add(assign.sportsBalls[i].template);
            }
        }

        if (ballTemplates.Count > 0)
            return;

        // Guided never calls Begin() — scan inactive root templates by name.
        string[] names =
        {
            "Basketball", "Volleyball", "Baseball", "Football",
            "American Football", "AmericanFootball", "Soccer", "Beach Ball"
        };
        Transform[] transforms = Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (int n = 0; n < names.Length; n++)
        {
            for (int i = 0; i < transforms.Length; i++)
            {
                Transform t = transforms[i];
                if (t == null || t.parent != null || t.name != names[n])
                    continue;
                if (!ballTemplates.Contains(t.gameObject))
                {
                    t.gameObject.SetActive(false);
                    ballTemplates.Add(t.gameObject);
                }
                break;
            }
        }
    }

    GameObject FindTemplateForKind(BallDropKind want)
    {
        EnsureTemplatesFromScene();
        for (int i = 0; i < ballTemplates.Count; i++)
        {
            if (ballTemplates[i] != null && BallDropPhaseConfig.NameMatchesKind(ballTemplates[i].name, want))
                return ballTemplates[i];
        }

        return null;
    }

    Vector3 PickSpawnPosition()
    {
        if (spawnPoints == null || spawnPoints.Length == 0)
            return new Vector3(0f, 1.9f, 0.35f);

        Camera view = Camera.main;
        if (view == null)
            return spawnPoints[spawnPoints.Length / 2].position;

        Vector3 look = view.transform.position + view.transform.forward * 0.45f;
        look.y = spawnPoints[0].position.y;

        int best = 0;
        float bestDist = float.MaxValue;
        for (int i = 0; i < spawnPoints.Length; i++)
        {
            if (spawnPoints[i] == null)
                continue;

            float dist = Vector3.Distance(spawnPoints[i].position, look);
            if (dist >= bestDist)
                continue;

            bestDist = dist;
            best = i;
        }

        return spawnPoints[best].position;
    }

    GameObject SpawnWrapped(
        GameObject template,
        bool forLeftHand,
        int tier,
        Vector3 position,
        float fallSpeed,
        BallDropAction action,
        BallDropKind kind)
    {
        GameObject root = new GameObject(template.name);
        root.transform.SetPositionAndRotation(position, Quaternion.identity);

        SphereCollider ballCollider = root.AddComponent<SphereCollider>();
        ballCollider.radius = targetDiameter * 0.5f;
        ballCollider.isTrigger = false;

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.isKinematic = true;
        body.useGravity = false;

        GameObject visual = Instantiate(template);
        Collider[] extraColliders = visual.GetComponentsInChildren<Collider>(true);
        for (int i = 0; i < extraColliders.Length; i++)
            DestroyImmediate(extraColliders[i]);

        visual.transform.SetParent(root.transform, false);
        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;
        visual.SetActive(true);

        FitBallVisual fit = visual.AddComponent<FitBallVisual>();
        fit.targetDiameter = targetDiameter;
        fit.Fit();

        DropBall identity = root.AddComponent<DropBall>();
        identity.forLeftHand = forLeftHand;
        identity.tier = tier;
        identity.spawnedAt = Time.time;
        identity.requiredAction = action;
        identity.ballKind = kind;
        identity.templateName = template.name;

        BallFall fall = root.AddComponent<BallFall>();
        fall.fallSpeed = fallSpeed;
        root.AddComponent<BallCollision>();
        return root;
    }
}
