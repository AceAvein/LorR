using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit.Interactors;

/// <summary>Grip / Trigger / swing checks for Ball Drop phase actions.</summary>
public static class BallDropControllerInput
{
    const float Pressed = 0.55f;
    const float DeflectSpeed = 0.85f;

    static InputAction leftGrip;
    static InputAction rightGrip;
    static InputAction leftTrigger;
    static InputAction rightTrigger;
    static readonly List<UnityEngine.XR.InputDevice> DeviceBuffer = new List<UnityEngine.XR.InputDevice>(4);

    public static void EnsureBound()
    {
        if (leftGrip != null)
            return;

        leftGrip = Make("{LeftHand}/grip");
        rightGrip = Make("{RightHand}/grip");
        leftTrigger = Make("{LeftHand}/trigger");
        rightTrigger = Make("{RightHand}/trigger");
    }

    static InputAction Make(string path)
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
        BallDropAction action,
        IXRSelectInteractor interactor,
        out string failHint)
    {
        EnsureBound();
        failHint = null;
        bool left = IsLeft(interactor);
        float grip = Read(left ? leftGrip : rightGrip);
        float trigger = Read(left ? leftTrigger : rightTrigger);

        float speed = 0f;
        if (interactor != null)
        {
            Rigidbody body = interactor.transform.GetComponentInParent<Rigidbody>();
            if (body != null)
                speed = body.linearVelocity.magnitude;
            if (speed < 0.05f)
                speed = EstimateSpeed(left);
        }

        switch (action)
        {
            case BallDropAction.CatchGrip:
                // XR select is often grip-driven; require Grip pressed (Trigger may also be down).
                if (grip >= Pressed)
                    return true;
                failHint = "USE GRIP TO CATCH";
                return false;

            case BallDropAction.CatchTrigger:
                if (trigger >= Pressed)
                    return true;
                failHint = "USE TRIGGER (PINCH)";
                return false;

            case BallDropAction.Deflect:
                if (grip >= Pressed && speed >= DeflectSpeed)
                    return true;
                if (grip < Pressed)
                {
                    failHint = "GRIP + SWING TO DEFLECT";
                    return false;
                }

                failHint = "SWING FASTER TO DEFLECT";
                return false;

            default:
                return true;
        }
    }

    static float EstimateSpeed(bool leftHand)
    {
        DeviceBuffer.Clear();
        UnityEngine.XR.InputDevices.GetDevicesAtXRNode(
            leftHand ? UnityEngine.XR.XRNode.LeftHand : UnityEngine.XR.XRNode.RightHand,
            DeviceBuffer);
        for (int i = 0; i < DeviceBuffer.Count; i++)
        {
            if (DeviceBuffer[i].TryGetFeatureValue(UnityEngine.XR.CommonUsages.deviceVelocity, out Vector3 v))
                return v.magnitude;
        }

        return 0f;
    }

    static float Read(InputAction action)
    {
        return action != null ? action.ReadValue<float>() : 0f;
    }

    static bool IsLeft(IXRSelectInteractor interactor)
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
