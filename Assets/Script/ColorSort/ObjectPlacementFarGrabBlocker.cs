using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Filtering;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Blocks far / ray grab of Object Placement cargo while leaving the Near-Far UI beam
/// intact so Objective Start and other world UI stay reachable.
/// Near-hand (NearFar near casting / Direct) still works for items.
/// </summary>
public static class ObjectPlacementFarGrabBlocker
{
    static bool installed;
    static readonly List<XRSelectFilterDelegate> selectDelegates = new List<XRSelectFilterDelegate>();
    static readonly List<XRHoverFilterDelegate> hoverDelegates = new List<XRHoverFilterDelegate>();

    public static void Install()
    {
        if (installed)
            return;
        installed = true;

        NearFarInteractor[] nfs = Object.FindObjectsByType<NearFarInteractor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < nfs.Length; i++)
            WireNearFar(nfs[i]);

        XRRayInteractor[] rs = Object.FindObjectsByType<XRRayInteractor>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        for (int i = 0; i < rs.Length; i++)
            WireRay(rs[i]);
    }

    static void WireNearFar(NearFarInteractor nf)
    {
        if (nf == null)
            return;

        // Keep far casting + curve visuals enabled for Objective / world UI.
        // Filters alone reject far-region grabs of OP cargo.
        XRSelectFilterDelegate select = new XRSelectFilterDelegate((interactor, interactable) =>
            AllowNearFar(interactor, interactable));
        XRHoverFilterDelegate hover = new XRHoverFilterDelegate((interactor, interactable) =>
            AllowNearFarHover(interactor, interactable));

        nf.selectFilters.Add(select);
        nf.hoverFilters.Add(hover);
        selectDelegates.Add(select);
        hoverDelegates.Add(hover);
    }

    static void WireRay(XRRayInteractor ray)
    {
        if (ray == null)
            return;

        // Teleport rays stay; no Object Placement item may be hovered/selected by any ray.
        XRSelectFilterDelegate select = new XRSelectFilterDelegate((interactor, interactable) =>
            !ObjectPlacementHandOnlyFilter.IsOurGrabTarget(interactable));
        XRHoverFilterDelegate hover = new XRHoverFilterDelegate((interactor, interactable) =>
            !ObjectPlacementHandOnlyFilter.IsOurGrabTarget(interactable));

        ray.selectFilters.Add(select);
        ray.hoverFilters.Add(hover);
        selectDelegates.Add(select);
        hoverDelegates.Add(hover);
    }

    static bool AllowNearFar(IXRSelectInteractor interactor, IXRSelectInteractable interactable)
    {
        float reach;
        if (!ObjectPlacementHandOnlyFilter.IsOurGrabTarget(interactable, out reach))
            return true;

        // Far region / ray path — never grab OP cargo.
        if (interactor is NearFarInteractor nf && nf.selectionRegion.Value == NearFarInteractor.Region.Far)
            return false;

        return ObjectPlacementHandOnlyFilter.AllowsHandGrab(interactor, interactable, reach);
    }

    static bool AllowNearFarHover(IXRHoverInteractor interactor, IXRHoverInteractable interactable)
    {
        float reach;
        if (!ObjectPlacementHandOnlyFilter.IsOurGrabTarget(interactable, out reach))
            return true;

        if (interactor is NearFarInteractor nf && nf.selectionRegion.Value == NearFarInteractor.Region.Far)
            return false;

        return ObjectPlacementHandOnlyFilter.AllowsHandGrab(interactor, interactable as IXRInteractable, reach);
    }
}
