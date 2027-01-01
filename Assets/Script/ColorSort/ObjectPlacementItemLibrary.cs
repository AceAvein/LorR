using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Loads grocery meshes from Resources/ObjectPlacement/Items folders.
/// Beverages filtered to sealed / to-go (bible + catalog notes).
/// </summary>
public static class ObjectPlacementItemLibrary
{
    const string ResourcesRoot = "ObjectPlacement/Items";

    static readonly HashSet<string> SealedBeverageAllow = new HashSet<string>
    {
        "Drink_can",
        "Drink_can_small",
        "Drink_soda_can",
        "Drink_soda_bottle",
        "Drink_soda",
        "Drink_carton",
        "Drink_carton_small",
        "Drink_bag",
        "Drink_styrofoam"
    };

    static readonly HashSet<string> BeverageDeny = new HashSet<string>
    {
        "Drink_mug",
        "Drink_cup_tea",
        "Drink_cup_coffee",
        "Drink_frappe",
        "Drink_barrel",
        "Drink_soda_can_crushed"
    };

    static GameObject[] fruitPrefabs;
    static GameObject[] vegPrefabs;
    static GameObject[] beveragePrefabs;
    static GameObject[] fragilePrefabs;
    static GameObject[] gadgetPrefabs;

    public static void EnsureLoaded()
    {
        if (fruitPrefabs == null || fruitPrefabs.Length == 0)
            fruitPrefabs = LoadFolder(ObjectPlacementGroceryCatalog.CategoryFolders[0]);
        if (vegPrefabs == null || vegPrefabs.Length == 0)
            vegPrefabs = LoadFolder(ObjectPlacementGroceryCatalog.CategoryFolders[1]);
        if (beveragePrefabs == null || beveragePrefabs.Length == 0)
            beveragePrefabs = LoadFolder(ObjectPlacementGroceryCatalog.CategoryFolders[2], FilterBeverage);
        if (fragilePrefabs == null || fragilePrefabs.Length == 0)
            fragilePrefabs = LoadFolder(ObjectPlacementGroceryCatalog.CategoryFolders[3]);
        if (gadgetPrefabs == null || gadgetPrefabs.Length == 0)
            gadgetPrefabs = LoadFolder(ObjectPlacementGroceryCatalog.CategoryFolders[4]);
    }

    public static void ResetCache()
    {
        fruitPrefabs = null;
        vegPrefabs = null;
        beveragePrefabs = null;
        fragilePrefabs = null;
        gadgetPrefabs = null;
    }

    public static GameObject[] Fruits
    {
        get { EnsureLoaded(); return fruitPrefabs; }
    }

    public static GameObject[] Vegetables
    {
        get { EnsureLoaded(); return vegPrefabs; }
    }

    public static GameObject[] Beverages
    {
        get { EnsureLoaded(); return beveragePrefabs; }
    }

    public static GameObject[] Fragile
    {
        get { EnsureLoaded(); return fragilePrefabs; }
    }

    public static GameObject[] Gadgets
    {
        get { EnsureLoaded(); return gadgetPrefabs; }
    }

    public static GameObject[] ForKind(ObjectPlacementGroceryKind kind)
    {
        switch (kind)
        {
            case ObjectPlacementGroceryKind.Fruit: return Fruits;
            case ObjectPlacementGroceryKind.Vegetable: return Vegetables;
            case ObjectPlacementGroceryKind.Beverage: return Beverages;
            case ObjectPlacementGroceryKind.Fragile: return Fragile;
            case ObjectPlacementGroceryKind.Gadget: return Gadgets;
            default: return Fruits;
        }
    }

    public static int CountForKind(ObjectPlacementGroceryKind kind)
    {
        GameObject[] arr = ForKind(kind);
        return arr != null ? arr.Length : 0;
    }

    static bool FilterBeverage(GameObject go)
    {
        if (go == null)
            return false;
        string n = go.name;
        if (BeverageDeny.Contains(n))
            return false;
        if (SealedBeverageAllow.Count == 0)
            return true;
        return SealedBeverageAllow.Contains(n) || n.StartsWith("Drink_can") || n.StartsWith("Drink_carton") || n.StartsWith("Drink_soda") || n.StartsWith("Drink_bag") || n.StartsWith("Drink_styrofoam");
    }

    static GameObject[] LoadFolder(string folder, System.Func<GameObject, bool> filter = null)
    {
        string path = ResourcesRoot + "/" + folder;
        GameObject[] loaded = Resources.LoadAll<GameObject>(path);
        if (loaded == null || loaded.Length == 0)
        {
            Debug.LogWarning("ObjectPlacementItemLibrary: no assets at Resources/" + path);
            return System.Array.Empty<GameObject>();
        }

        List<GameObject> unique = new List<GameObject>(loaded.Length);
        HashSet<string> seen = new HashSet<string>();
        for (int i = 0; i < loaded.Length; i++)
        {
            GameObject go = loaded[i];
            if (go == null)
                continue;
            if (filter != null && !filter(go))
                continue;
            if (!seen.Add(go.name))
                continue;
            unique.Add(go);
        }

        return unique.ToArray();
    }

    public static GameObject Spawn(GameObject template, ObjectPlacementGroceryKind kind, Transform parent)
    {
        if (template == null)
            return null;

        GameObject instance = Object.Instantiate(template, parent);
        instance.name = template.name;
        instance.SetActive(true);

        // Hand-sized for VR player (~apple / tomato scale). Gadgets often huge.
        float targetSize = kind == ObjectPlacementGroceryKind.Gadget ? 0.16f : 0.18f;
        Bounds b = GetBounds(instance.transform);
        float maxDim = Mathf.Max(b.size.x, Mathf.Max(b.size.y, b.size.z));
        if (maxDim > 0.001f)
        {
            float scale = targetSize / maxDim;
            instance.transform.localScale *= scale;
        }

        ObjectPlacementGroceryItem item = instance.GetComponent<ObjectPlacementGroceryItem>();
        if (item == null)
            item = instance.AddComponent<ObjectPlacementGroceryItem>();
        item.Configure(template.name, kind);
        ApplyCategoryColors(instance, kind);
        return instance;
    }

    static void ApplyCategoryColors(GameObject instance, ObjectPlacementGroceryKind kind)
    {
        if (instance == null)
            return;
        if (kind != ObjectPlacementGroceryKind.Fruit && kind != ObjectPlacementGroceryKind.Vegetable)
            return;

        Material categoryMat = Resources.Load<Material>(
            kind == ObjectPlacementGroceryKind.Fruit
                ? "ObjectPlacement/OP_FruitYellow"
                : "ObjectPlacement/OP_VegRed");
        Color tint = kind == ObjectPlacementGroceryKind.Fruit
            ? new Color(0.95f, 0.82f, 0.12f, 1f)
            : new Color(0.82f, 0.12f, 0.10f, 1f);

        Renderer[] renderers = instance.GetComponentsInChildren<Renderer>(true);
        MaterialPropertyBlock block = new MaterialPropertyBlock();
        for (int i = 0; i < renderers.Length; i++)
        {
            Renderer renderer = renderers[i];
            if (renderer == null)
                continue;

            if (categoryMat != null)
                renderer.sharedMaterial = categoryMat;

            renderer.GetPropertyBlock(block);
            block.SetColor("_BaseColor", tint);
            block.SetColor("_Color", tint);
            renderer.SetPropertyBlock(block);
        }
    }

    static Bounds GetBounds(Transform root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>(true);
        if (renderers.Length == 0)
            return new Bounds(root.position, Vector3.one * 0.08f);

        Bounds b = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            b.Encapsulate(renderers[i].bounds);
        return b;
    }
}
