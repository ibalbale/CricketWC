using UnityEngine;
using UnityEngine.InputSystem;

public class BowlerControl : MonoBehaviour
{
    public Transform Marker;
    public float Line01 { get; private set; } = 0.5f;
    public float Length01 { get; private set; } = 0.62f;
    public DeliveryKind Kind { get; private set; } = DeliveryKind.Medium;
    public bool HumanControl { get; set; }

    public Vector3 BouncePoint
    {
        get
        {
            float x = Mathf.Lerp(-0.48f, 0.48f, Line01);
            float z = Mathf.Lerp(1.4f, 7.1f, Length01);
            if (Kind == DeliveryKind.Yorker)
            {
                z = 8.3f;
            }
            else if (Kind == DeliveryKind.Bouncer)
            {
                z = 1.1f;
            }

            return new Vector3(x, PitchDimensions.BallRadius, z);
        }
    }

    public void ResetAim()
    {
        Line01 = 0.5f;
        Length01 = 0.62f;
        RefreshMarker();
    }

    public void SetAim(float line01, float length01)
    {
        Line01 = Mathf.Clamp01(line01);
        Length01 = Mathf.Clamp01(length01);
        RefreshMarker();
    }

    public void SetKind(DeliveryKind kind)
    {
        Kind = kind;
        RefreshMarker();
    }

    public void CycleKind()
    {
        Kind = (DeliveryKind)(((int)Kind + 1) % 6);
        RefreshMarker();
    }

    void Update()
    {
        if (HumanControl)
        {
            Keyboard cycle = Keyboard.current;
            if (cycle != null && cycle.qKey.wasPressedThisFrame)
            {
                CycleKind();
            }

            float line = 0f;
            float length = 0f;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null)
            {
                if (keyboard.leftArrowKey.isPressed || keyboard.aKey.isPressed)
                {
                    line -= 1f;
                }

                if (keyboard.rightArrowKey.isPressed || keyboard.dKey.isPressed)
                {
                    line += 1f;
                }

                if (keyboard.upArrowKey.isPressed || keyboard.wKey.isPressed)
                {
                    length += 1f;
                }

                if (keyboard.downArrowKey.isPressed || keyboard.sKey.isPressed)
                {
                    length -= 1f;
                }
            }

            Gamepad pad = Gamepad.current;
            if (pad != null)
            {
                line += pad.leftStick.x.ReadValue();
                length += pad.leftStick.y.ReadValue();
            }

            if (Mathf.Abs(line) > 0.01f || Mathf.Abs(length) > 0.01f)
            {
                SetAim(Line01 + line * 0.55f * Time.deltaTime, Length01 + length * 0.55f * Time.deltaTime);
            }
        }

        RefreshMarker();
    }

    void RefreshMarker()
    {
        if (Marker == null)
        {
            return;
        }

        Marker.gameObject.SetActive(HumanControl);
        Marker.position = BouncePoint + Vector3.up * 0.03f;
    }
}
