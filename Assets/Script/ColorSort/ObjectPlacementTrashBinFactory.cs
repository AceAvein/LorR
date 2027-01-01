using UnityEngine;

/// <summary>
/// Builds a black floor trash bin from primitives so missed groceries can fall in.
/// </summary>
public static class ObjectPlacementTrashBinFactory
{
    public const string ObjectName = "Trash Bin";
    public const float Height = 0.64f;
    public const float OuterRadius = 0.21f;

    const int MeshSegments = 28;
    const float WallThickness = 0.024f;

    static Material bodyMat;
    static Material rimMat;
    static Material interiorMat;
    static Material lidMat;
    static PhysicsMaterial binPhys;
    static Mesh outerShellMesh;
    static Mesh innerCavityMesh;
    static Mesh rimRingMesh;

    public static GameObject Create()
    {
        GameObject root = new GameObject(ObjectName);
        root.AddComponent<ObjectPlacementTrashBin>();
        EnsureVisuals(root.transform);
        return root;
    }

    public static void EnsureVisuals(Transform root)
    {
        if (root == null)
            return;

        HideLegacyCube(root);
        if (HasOpenCavity(root))
            return;

        ClearChildren(root);
        EnsureMaterials();
        EnsureMeshes();

        MeshObject(root, "HollowShell", outerShellMesh, bodyMat, Vector3.zero, Quaternion.identity);
        MeshObject(root, "InnerCavity", innerCavityMesh, interiorMat, Vector3.zero, Quaternion.identity);
        MeshObject(root, "Rim", rimRingMesh, rimMat, Vector3.zero, Quaternion.identity);

        Transform baseRing = Prim(root, "Base", PrimitiveType.Cylinder, rimMat,
            new Vector3(0f, 0.02f, 0f),
            Quaternion.identity,
            new Vector3(OuterRadius * 2.08f, 0.02f, OuterRadius * 2.08f));
        StripCollider(baseRing);

        Transform lid = Prim(root, "Lid", PrimitiveType.Cylinder, lidMat,
            new Vector3(0f, Height + 0.02f, -OuterRadius * 0.92f),
            Quaternion.Euler(68f, 0f, 0f),
            new Vector3(OuterRadius * 1.92f, 0.014f, OuterRadius * 1.92f));
        StripCollider(lid);

        Transform lidHandle = Prim(root, "LidHandle", PrimitiveType.Cube, rimMat,
            new Vector3(0f, Height + 0.10f, -OuterRadius * 1.18f),
            Quaternion.Euler(68f, 0f, 0f),
            new Vector3(0.08f, 0.018f, 0.028f));
        StripCollider(lidHandle);

        Transform leftHandle = Prim(root, "HandleLeft", PrimitiveType.Cube, rimMat,
            new Vector3(-OuterRadius - 0.018f, Height * 0.62f, 0f),
            Quaternion.identity,
            new Vector3(0.028f, 0.08f, 0.07f));
        StripCollider(leftHandle);

        Transform rightHandle = Prim(root, "HandleRight", PrimitiveType.Cube, rimMat,
            new Vector3(OuterRadius + 0.018f, Height * 0.62f, 0f),
            Quaternion.identity,
            new Vector3(0.028f, 0.08f, 0.07f));
        StripCollider(rightHandle);

        Transform floor = Prim(root, "Floor", PrimitiveType.Cylinder, interiorMat,
            new Vector3(0f, 0.04f, 0f),
            Quaternion.identity,
            new Vector3((OuterRadius - WallThickness) * 1.85f, 0.012f, (OuterRadius - WallThickness) * 1.85f));
        Renderer floorRenderer = floor.GetComponent<Renderer>();
        if (floorRenderer != null)
            floorRenderer.enabled = false;
        Collider floorCol = floor.GetComponent<Collider>();
        if (floorCol != null)
        {
            floorCol.isTrigger = false;
            floorCol.sharedMaterial = BinPhys();
        }

        BuildWalls(root);
    }

    public static Vector3 DefaultWorldPosition()
    {
        ObjectPlacementStation station = Object.FindAnyObjectByType<ObjectPlacementStation>();
        Transform belt = station != null ? station.ItemBelt : null;
        float dir = -1f;
        Vector3 end = belt != null
            ? ObjectPlacementStation.BeltStopPoint(belt, dir, 0.02f)
            : (station != null ? station.transform.position : Vector3.zero);
        Vector3 along = belt != null ? belt.right * dir : Vector3.left;
        Vector3 pos = end + along * 0.30f;

        float floorY = 0f;
        RaycastHit hit;
        Vector3 rayOrigin = new Vector3(pos.x, end.y + 0.4f, pos.z);
        if (Physics.Raycast(rayOrigin, Vector3.down, out hit, 3.5f, ~0, QueryTriggerInteraction.Ignore))
            floorY = hit.point.y;
        pos.y = floorY;
        return pos;
    }

    static void BuildWalls(Transform root)
    {
        const int segments = 8;
        float wallHeight = Height - 0.08f;
        float wallY = 0.05f + wallHeight * 0.5f;
        float radius = OuterRadius - 0.012f;
        float wallWidth = (2f * Mathf.PI * radius) / segments + 0.02f;

        for (int i = 0; i < segments; i++)
        {
            float angle = i * (360f / segments);
            Quaternion rot = Quaternion.Euler(0f, angle, 0f);
            Vector3 pos = rot * new Vector3(0f, wallY, radius);
            Transform wall = Prim(root, "Wall" + i, PrimitiveType.Cube, bodyMat, pos, rot,
                new Vector3(wallWidth, wallHeight, 0.035f));
            Renderer renderer = wall.GetComponent<Renderer>();
            if (renderer != null)
                renderer.enabled = false;

            Collider col = wall.GetComponent<Collider>();
            if (col != null)
            {
                col.isTrigger = false;
                col.sharedMaterial = BinPhys();
            }
        }
    }

    static bool HasOpenCavity(Transform root)
    {
        Transform shell = root.Find("HollowShell");
        Transform cavity = root.Find("InnerCavity");
        if (shell == null || cavity == null || root.Find("Floor") == null)
            return false;

        MeshFilter shellMesh = shell.GetComponent<MeshFilter>();
        MeshFilter cavityMesh = cavity.GetComponent<MeshFilter>();
        return shellMesh != null && shellMesh.sharedMesh != null
            && cavityMesh != null && cavityMesh.sharedMesh != null;
    }

    static void EnsureMeshes()
    {
        if (outerShellMesh == null)
            outerShellMesh = BuildOuterShell();
        if (innerCavityMesh == null)
            innerCavityMesh = BuildInnerCavity();
        if (rimRingMesh == null)
            rimRingMesh = BuildRimRing();
    }

    static Mesh BuildOuterShell()
    {
        Mesh mesh = new Mesh();
        mesh.name = "OP_TrashBinOuterShell";
        ListBuild tube = new ListBuild();
        AddCylinderWall(tube, OuterRadius, 0.03f, Height - 0.01f, MeshSegments, true);
        AddDisk(tube, OuterRadius, 0.03f, MeshSegments, false);
        mesh.SetVertices(tube.vertices);
        mesh.SetNormals(tube.normals);
        mesh.SetTriangles(tube.triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh BuildInnerCavity()
    {
        float innerR = OuterRadius - WallThickness;
        Mesh mesh = new Mesh();
        mesh.name = "OP_TrashBinInnerCavity";
        ListBuild tube = new ListBuild();
        AddCylinderWall(tube, innerR, 0.055f, Height - 0.012f, MeshSegments, false);
        AddDisk(tube, innerR, 0.055f, MeshSegments, true);
        mesh.SetVertices(tube.vertices);
        mesh.SetNormals(tube.normals);
        mesh.SetTriangles(tube.triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static Mesh BuildRimRing()
    {
        float innerR = OuterRadius - WallThickness;
        Mesh mesh = new Mesh();
        mesh.name = "OP_TrashBinRimRing";
        ListBuild tube = new ListBuild();
        AddRing(tube, innerR, OuterRadius + 0.018f, Height, MeshSegments, true);
        AddRing(tube, innerR, OuterRadius + 0.018f, Height - 0.028f, MeshSegments, false);
        AddCylinderWall(tube, OuterRadius + 0.018f, Height - 0.028f, Height, MeshSegments, true);
        AddCylinderWall(tube, innerR, Height - 0.028f, Height, MeshSegments, false);
        mesh.SetVertices(tube.vertices);
        mesh.SetNormals(tube.normals);
        mesh.SetTriangles(tube.triangles, 0);
        mesh.RecalculateBounds();
        return mesh;
    }

    static void AddCylinderWall(ListBuild build, float radius, float y0, float y1, int segments, bool outward)
    {
        int start = build.vertices.Count;
        for (int i = 0; i <= segments; i++)
        {
            float t = (i / (float)segments) * Mathf.PI * 2f;
            float x = Mathf.Cos(t) * radius;
            float z = Mathf.Sin(t) * radius;
            Vector3 n = new Vector3(Mathf.Cos(t), 0f, Mathf.Sin(t));
            if (!outward)
                n = -n;
            build.vertices.Add(new Vector3(x, y0, z));
            build.vertices.Add(new Vector3(x, y1, z));
            build.normals.Add(n);
            build.normals.Add(n);
        }

        for (int i = 0; i < segments; i++)
        {
            int i0 = start + i * 2;
            int i1 = i0 + 1;
            int i2 = i0 + 2;
            int i3 = i0 + 3;
            if (outward)
            {
                build.triangles.Add(i0);
                build.triangles.Add(i1);
                build.triangles.Add(i2);
                build.triangles.Add(i2);
                build.triangles.Add(i1);
                build.triangles.Add(i3);
            }
            else
            {
                build.triangles.Add(i0);
                build.triangles.Add(i2);
                build.triangles.Add(i1);
                build.triangles.Add(i2);
                build.triangles.Add(i3);
                build.triangles.Add(i1);
            }
        }
    }

    static void AddDisk(ListBuild build, float radius, float y, int segments, bool up)
    {
        int center = build.vertices.Count;
        Vector3 n = up ? Vector3.up : Vector3.down;
        build.vertices.Add(new Vector3(0f, y, 0f));
        build.normals.Add(n);
        int ring = build.vertices.Count;
        for (int i = 0; i <= segments; i++)
        {
            float t = (i / (float)segments) * Mathf.PI * 2f;
            build.vertices.Add(new Vector3(Mathf.Cos(t) * radius, y, Mathf.Sin(t) * radius));
            build.normals.Add(n);
        }

        for (int i = 0; i < segments; i++)
        {
            if (up)
            {
                build.triangles.Add(center);
                build.triangles.Add(ring + i + 1);
                build.triangles.Add(ring + i);
            }
            else
            {
                build.triangles.Add(center);
                build.triangles.Add(ring + i);
                build.triangles.Add(ring + i + 1);
            }
        }
    }

    static void AddRing(ListBuild build, float innerR, float outerR, float y, int segments, bool up)
    {
        int start = build.vertices.Count;
        Vector3 n = up ? Vector3.up : Vector3.down;
        for (int i = 0; i <= segments; i++)
        {
            float t = (i / (float)segments) * Mathf.PI * 2f;
            float c = Mathf.Cos(t);
            float s = Mathf.Sin(t);
            build.vertices.Add(new Vector3(c * innerR, y, s * innerR));
            build.vertices.Add(new Vector3(c * outerR, y, s * outerR));
            build.normals.Add(n);
            build.normals.Add(n);
        }

        for (int i = 0; i < segments; i++)
        {
            int i0 = start + i * 2;
            int i1 = i0 + 1;
            int i2 = i0 + 2;
            int i3 = i0 + 3;
            if (up)
            {
                build.triangles.Add(i0);
                build.triangles.Add(i2);
                build.triangles.Add(i1);
                build.triangles.Add(i1);
                build.triangles.Add(i2);
                build.triangles.Add(i3);
            }
            else
            {
                build.triangles.Add(i0);
                build.triangles.Add(i1);
                build.triangles.Add(i2);
                build.triangles.Add(i1);
                build.triangles.Add(i3);
                build.triangles.Add(i2);
            }
        }
    }

    static Transform MeshObject(
        Transform parent,
        string name,
        Mesh mesh,
        Material mat,
        Vector3 localPos,
        Quaternion localRot)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = Vector3.one;
        MeshFilter filter = go.AddComponent<MeshFilter>();
        filter.sharedMesh = mesh;
        MeshRenderer renderer = go.AddComponent<MeshRenderer>();
        if (mat != null)
            renderer.sharedMaterial = mat;
        return go.transform;
    }

    sealed class ListBuild
    {
        public readonly System.Collections.Generic.List<Vector3> vertices = new System.Collections.Generic.List<Vector3>();
        public readonly System.Collections.Generic.List<Vector3> normals = new System.Collections.Generic.List<Vector3>();
        public readonly System.Collections.Generic.List<int> triangles = new System.Collections.Generic.List<int>();
    }

    static Transform Prim(
        Transform parent,
        string name,
        PrimitiveType type,
        Material mat,
        Vector3 localPos,
        Quaternion localRot,
        Vector3 localScale)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localRotation = localRot;
        go.transform.localScale = localScale;

        Renderer renderer = go.GetComponent<Renderer>();
        if (renderer != null && mat != null)
            renderer.sharedMaterial = mat;

        return go.transform;
    }

    static void HideLegacyCube(Transform root)
    {
        MeshRenderer renderer = root.GetComponent<MeshRenderer>();
        if (renderer != null)
            renderer.enabled = false;

        Collider col = root.GetComponent<Collider>();
        if (col != null)
            col.enabled = false;
    }

    static void ClearChildren(Transform root)
    {
        for (int i = root.childCount - 1; i >= 0; i--)
        {
            Transform child = root.GetChild(i);
            if (Application.isPlaying)
                Object.Destroy(child.gameObject);
            else
                Object.DestroyImmediate(child.gameObject);
        }
    }

    static void StripCollider(Transform t)
    {
        if (t == null)
            return;
        Collider col = t.GetComponent<Collider>();
        if (col == null)
            return;
        if (Application.isPlaying)
            Object.Destroy(col);
        else
            Object.DestroyImmediate(col);
    }

    static void EnsureMaterials()
    {
        if (bodyMat == null)
            bodyMat = MakeMat("OP_TrashBinBlack", new Color(0.05f, 0.05f, 0.055f), 0.12f, 0.28f);
        if (rimMat == null)
            rimMat = MakeMat("OP_TrashBinRim", new Color(0.12f, 0.12f, 0.13f), 0.22f, 0.34f);
        if (interiorMat == null)
        {
            interiorMat = MakeMat("OP_TrashBinInterior", new Color(0.02f, 0.02f, 0.025f), 0.04f, 0.18f);
            if (interiorMat.HasProperty("_Cull"))
                interiorMat.SetFloat("_Cull", 0f);
        }
        if (lidMat == null)
            lidMat = MakeMat("OP_TrashBinLid", new Color(0.07f, 0.07f, 0.075f), 0.14f, 0.30f);
    }

    static Material MakeMat(string name, Color color, float metallic, float smoothness)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
            shader = Shader.Find("Standard");
        if (shader == null)
            shader = Shader.Find("Sprites/Default");

        Material mat = new Material(shader);
        mat.name = name;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_Color"))
            mat.SetColor("_Color", color);
        if (mat.HasProperty("_Metallic"))
            mat.SetFloat("_Metallic", metallic);
        if (mat.HasProperty("_Smoothness"))
            mat.SetFloat("_Smoothness", smoothness);
        if (mat.HasProperty("_Glossiness"))
            mat.SetFloat("_Glossiness", smoothness);
        return mat;
    }

    static PhysicsMaterial BinPhys()
    {
        if (binPhys != null)
            return binPhys;

        binPhys = new PhysicsMaterial("OP_TrashBinPhys");
        binPhys.bounciness = 0.02f;
        binPhys.dynamicFriction = 0.55f;
        binPhys.staticFriction = 0.6f;
        binPhys.bounceCombine = PhysicsMaterialCombine.Minimum;
        binPhys.frictionCombine = PhysicsMaterialCombine.Average;
        return binPhys;
    }
}
