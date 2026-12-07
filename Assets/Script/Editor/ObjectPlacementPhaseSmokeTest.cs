#if UNITY_EDITOR
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Edit-mode validation for Object Placement Phase I–IV assets + config.
/// Menu: LorR / Object Placement / Validate Phase I-IV
/// </summary>
public static class ObjectPlacementPhaseSmokeTest
{
    const string ColorSortScenePath = "Assets/Scenes/Scene Simulation/Color Sort.unity";

    [MenuItem("LorR/Object Placement/Validate Phase I-IV")]
    public static void Validate()
    {
        ValidateInternal(showDialog: true);
    }

    /// <summary>Batch-mode entry: Unity -executeMethod ObjectPlacementPhaseSmokeTest.ValidateBatch</summary>
    public static void ValidateBatch()
    {
        int fails = ValidateInternal(showDialog: false);
        if (fails > 0)
            EditorApplication.Exit(1);
        else
            EditorApplication.Exit(0);
    }

    static int ValidateInternal(bool showDialog)
    {
        StringBuilder log = new StringBuilder();
        int fails = 0;

        ObjectPlacementItemLibrary.ResetCache();
        ObjectPlacementItemLibrary.EnsureLoaded();

        Check(log, ref fails, ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Fruit) >= 5,
            "Fruits in Resources (>=5) = " + ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Fruit));
        Check(log, ref fails, ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Vegetable) >= 5,
            "Vegetables in Resources (>=5) = " + ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Vegetable));
        Check(log, ref fails, ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Beverage) >= 3,
            "Sealed beverages in Resources (>=3) = " + ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Beverage));
        Check(log, ref fails, ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Fragile) >= 5,
            "Fragile in Resources (>=5) = " + ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Fragile));
        Check(log, ref fails, ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Gadget) >= 5,
            "Gadgets in Resources (>=5) = " + ObjectPlacementItemLibrary.CountForKind(ObjectPlacementGroceryKind.Gadget));

        for (int phase = 1; phase <= 4; phase++)
        {
            ObjectPlacementPhaseSettings s = ObjectPlacementPhaseConfig.Get(phase);
            Check(log, ref fails, s.phase == phase, "Phase " + phase + " settings.phase");
            Check(log, ref fails, s.setCount >= 1, "Phase " + phase + " setCount=" + s.setCount);
            Check(log, ref fails, s.itemsPerSet >= 1, "Phase " + phase + " itemsPerSet=" + s.itemsPerSet);
            Check(log, ref fails, s.kinds != null && s.kinds.Length >= 2,
                "Phase " + phase + " kinds=" + (s.kinds != null ? s.kinds.Length : 0));

            if (phase == 1)
            {
                Check(log, ref fails, s.setCount == 3 && s.itemsPerSet == 10 && !s.timeLimited,
                    "Phase I = 3×10 no timer");
                Check(log, ref fails, s.kinds.Length == 2, "Phase I kinds = Fruit+Veg");
            }
            else if (phase == 2)
            {
                Check(log, ref fails, s.timeLimited && Mathf.Approximately(s.timeLimitSec, 30f),
                    "Phase II timer 30s");
                Check(log, ref fails, s.kinds.Length == 3, "Phase II kinds = 3");
            }
            else if (phase == 3)
            {
                Check(log, ref fails, s.timeLimited && Mathf.Approximately(s.timeLimitSec, 25f),
                    "Phase III timer 25s");
                Check(log, ref fails, s.kinds.Length == 4, "Phase III kinds = 4");
            }
            else if (phase == 4)
            {
                Check(log, ref fails, s.timeLimited && Mathf.Approximately(s.timeLimitSec, 20f),
                    "Phase IV timer 20s");
                Check(log, ref fails, s.swapBoxesEveryFive, "Phase IV box swap every 5");
                Check(log, ref fails, s.kinds.Length == 5, "Phase IV kinds = 5");
            }

            // Balanced batch uses real templates.
            var batch = new List<(GameObject template, ObjectPlacementGroceryKind kind)>();
            ObjectPlacementPhaseConfig.BuildBalancedBatch(
                s,
                kind =>
                {
                    GameObject[] arr = ObjectPlacementItemLibrary.ForKind(kind);
                    return arr != null && arr.Length > 0 ? arr[0] : null;
                },
                batch);
            Check(log, ref fails, batch.Count == s.itemsPerSet,
                "Phase " + phase + " batch size " + batch.Count + "/" + s.itemsPerSet);
        }

        Check(log, ref fails,
            ObjectPlacementPhaseConfig.BoxForKind(ObjectPlacementGroceryKind.Fruit) == ObjectPlacementSortBox.BoxId.Yellow,
            "Fruit → Yellow");
        Check(log, ref fails,
            ObjectPlacementPhaseConfig.BoxForKind(ObjectPlacementGroceryKind.Vegetable) == ObjectPlacementSortBox.BoxId.Red,
            "Veg → Red");
        Check(log, ref fails,
            ObjectPlacementPhaseConfig.BoxForKind(ObjectPlacementGroceryKind.Beverage) == ObjectPlacementSortBox.BoxId.Blue,
            "Beverage → Blue");
        Check(log, ref fails,
            ObjectPlacementPhaseConfig.BoxForKind(ObjectPlacementGroceryKind.Fragile) == ObjectPlacementSortBox.BoxId.Green,
            "Fragile → Green");
        Check(log, ref fails,
            ObjectPlacementPhaseConfig.BoxForKind(ObjectPlacementGroceryKind.Gadget) == ObjectPlacementSortBox.BoxId.Brown,
            "Gadget → Brown");

        Check(log, ref fails,
            ObjectPlacementPhaseConfig.ResolveInputMode(1, ObjectPlacementGroceryKind.Fruit) == ObjectPlacementInputMode.GripOnly,
            "Phase I Fruit = GripOnly");
        Check(log, ref fails,
            ObjectPlacementPhaseConfig.ResolveInputMode(1, ObjectPlacementGroceryKind.Vegetable) == ObjectPlacementInputMode.TriggerOnly,
            "Phase I Veg = TriggerOnly");
        Check(log, ref fails,
            ObjectPlacementPhaseConfig.ResolveInputMode(2, ObjectPlacementGroceryKind.Beverage) == ObjectPlacementInputMode.GripAndTrigger,
            "Phase II Beverage = Grip+Trigger");
        Check(log, ref fails,
            ObjectPlacementPhaseConfig.RequiresApproachFromBelow(ObjectPlacementGroceryKind.Fragile),
            "Fragile requires approach from below");

        Scene scene = EditorSceneManager.OpenScene(ColorSortScenePath, OpenSceneMode.Single);
        Check(log, ref fails, scene.IsValid(), "Opened Color Sort scene");
        if (scene.IsValid())
        {
            Check(log, ref fails, GameObject.Find("Yellow Box") != null, "Scene Yellow Box");
            Check(log, ref fails, GameObject.Find("Red Box") != null, "Scene Red Box");
            Check(log, ref fails, GameObject.Find("Blue Box") != null, "Scene Blue Box");
            Check(log, ref fails, GameObject.Find("Green Box") != null, "Scene Green Box");
            Check(log, ref fails, GameObject.Find("Brown Box") != null, "Scene Brown Box");

            ObjectPlacementStation station = Object.FindAnyObjectByType<ObjectPlacementStation>();
            Check(log, ref fails, station != null, "ObjectPlacementStation present");
        }

        // Simulate SelectedPhase persistence without play mode side effects.
        int previous = ProgressionSessionContext.SelectedPhase;
        try
        {
            for (int phase = 1; phase <= 4; phase++)
            {
                ProgressionSessionContext.Set(ProgressionConfig.ObjectPlacement, ProgressionConfig.ModeUnguided, phase);
                Check(log, ref fails, ObjectPlacementPhaseConfig.ActivePhase == phase,
                    "SelectedPhase " + phase + " → ActivePhase");
            }
        }
        finally
        {
            ProgressionSessionContext.SelectedPhase = previous;
        }

        string summary = fails == 0 ? "PASS" : "FAIL (" + fails + ")";
        Debug.Log("[ObjectPlacementPhaseSmoke] " + summary + "\n" + log);
        if (showDialog)
            EditorUtility.DisplayDialog("Object Placement Phase I–IV", summary + "\n\n" + log, "OK");
        return fails;
    }

    static void Check(StringBuilder log, ref int fails, bool ok, string label)
    {
        log.AppendLine((ok ? "[PASS] " : "[FAIL] ") + label);
        if (!ok)
        {
            fails++;
            Debug.LogError("[ObjectPlacementPhaseSmoke] FAIL " + label);
        }
        else
        {
            Debug.Log("[ObjectPlacementPhaseSmoke] PASS " + label);
        }
    }
}
#endif
