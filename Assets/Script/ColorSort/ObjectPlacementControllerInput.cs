using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>
/// Reads NDH Grip / Trigger / Joystick for Object Placement input rules.
/// </summary>
public static class ObjectPlacementControllerInput
{
    const float Pressed = 0.55f;
    const float ReleasedMax = 0.35f;
    const float StickMin = 0.45f;

    static InputAction leftGrip;
    static InputAction rightGrip;
    static InputAction leftTrigger;
    static InputAction rightTrigger;
    static InputAction leftStick;
    static InputAction rightStick;
    static readonly List<UnityEngine.XR.InputDevice> DeviceBuffer = new List<UnityEngine.XR.InputDevice>(4);

    public static void EnsureBound()
    {
        if (leftGrip != null)
            return;

        leftGrip = MakeValue("{LeftHand}/grip");
        rightGrip = MakeValue("{RightHand}/grip");
        leftTrigger = MakeValue("{LeftHand}/trigger");
        rightTrigger = MakeValue("{RightHand}/trigger");
        leftStick = MakeValue("{LeftHand}/primary2DAxis");
        rightStick = MakeValue("{RightHand}/primary2DAxis");
    }

    static InputAction MakeValue(string path)
    {
        InputAction action = new InputAction(type: InputActionType.Value, binding: "<XRController>" + path);
        action.Enable();
        return action;
    }

    public static float ReadGrip(bool leftHand)
    {
        EnsureBound();
        float v = Read(leftHand ? leftGrip : rightGrip);
        // Some runtimes report 0 on Input System but still expose XR CommonUsages.
        if (v < 0.05f)
            v = Mathf.Max(v, ReadDeviceAxis(leftHand, UnityEngine.XR.CommonUsages.grip));
        return v;
    }

    public static float ReadTrigger(bool leftHand)
    {
        EnsureBound();
        float v = Read(leftHand ? leftTrigger : rightTrigger);
        if (v < 0.05f)
            v = Mathf.Max(v, ReadDeviceAxis(leftHand, UnityEngine.XR.CommonUsages.trigger));
        return v;
    }

    static float ReadDeviceAxis(bool leftHand, UnityEngine.XR.InputFeatureUsage<float> usage)
    {
        DeviceBuffer.Clear();
        UnityEngine.XR.InputDevices.GetDevicesAtXRNode(
            leftHand ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand,
            DeviceBuffer);
        float best = 0f;
        for (int i = 0; i < DeviceBuffer.Count; i++)
        {
            if (DeviceBuffer[i].TryGetFeatureValue(usage, out float value) && value > best)
                best = value;
        }
        return best;
    }

    public static bool TryValidate(
        ObjectPlacementInputMode mode,
        IXRSelectInteractor interactor,
        out string failHint)
    {
        EnsureBound();
        failHint = null;

        bool left = IsLeftHand(interactor);
        float grip = ReadGrip(left);
        float trigger = ReadTrigger(left);
        Vector2 stick = ReadStick(left ? leftStick : rightStick);

        switch (mode)
        {
            case ObjectPlacementInputMode.GripOnly:
                if (grip >= Pressed && trigger <= ReleasedMax)
                    return true;
                failHint = "USE GRIP ONLY";
                return false;

            case ObjectPlacementInputMode.Grip:
            case ObjectPlacementInputMode.TimedGrip:
                if (grip >= Pressed)
                    return true;
                failHint = "USE GRIP";
                return false;

            case ObjectPlacementInputMode.TriggerOnly:
                // XR select may still use grip; require Trigger pressed as the rule.
                if (trigger >= Pressed)
                    return true;
                failHint = "USE TRIGGER";
                return false;

            case ObjectPlacementInputMode.Trigger:
            case ObjectPlacementInputMode.TimedTrigger:
                if (trigger >= Pressed)
                    return true;
                failHint = "USE TRIGGER";
                return false;

            case ObjectPlacementInputMode.GripAndTrigger:
                if (grip >= Pressed && trigger >= Pressed)
                    return true;
                failHint = "USE GRIP+TRIGGER";
                return false;

            case ObjectPlacementInputMode.JoystickAndGrip:
                if (grip >= Pressed && stick.magnitude >= StickMin)
                    return true;
                failHint = "JOYSTICK + GRIP";
                return false;

            default:
                return true;
        }
    }

    public static bool IsTimedMode(ObjectPlacementInputMode mode)
    {
        return mode == ObjectPlacementInputMode.TimedGrip
               || mode == ObjectPlacementInputMode.TimedTrigger;
    }

    static float Read(InputAction action)
    {
        return action != null ? action.ReadValue<float>() : 0f;
    }

    static Vector2 ReadStick(InputAction action)
    {
        return action != null ? action.ReadValue<Vector2>() : Vector2.zero;
    }

    static bool IsLeftHand(IXRSelectInteractor interactor)
    {
        if (interactor == null)
            return true;

        if (interactor.handedness == InteractorHandedness.Left)
            return true;
        if (interactor.handedness == InteractorHandedness.Right)
            return false;

        Transform t = interactor.transform;
        while (t != null)
        {
            string n = t.name;
            if (n.IndexOf("left", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return true;
            if (n.IndexOf("right", System.StringComparison.OrdinalIgnoreCase) >= 0)
                return false;
            t = t.parent;
        }

        return ProfileManager.IsNonDominantLeft();
    }
}
