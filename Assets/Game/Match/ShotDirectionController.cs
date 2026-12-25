using UnityEngine;
using UnityEngine.InputSystem;

public enum ShotIntent
{
    Ground,
    Defensive,
    Lofted
}

public enum ShotDirection
{
    StraightDrive,
    CoverDrive,
    ExtraCoverDrive,
    SquareCut,
    LateCut,
    LegGlance,
    PullShot,
    OnDrive
}

public class ShotDirectionController : MonoBehaviour
{
    public bool LeftHanded;
    public bool HumanControl = true;
    public ShotIntent Intent { get; private set; } = ShotIntent.Ground;
    public ShotDirection Direction { get; private set; } = ShotDirection.StraightDrive;
    public Vector3 WorldDirection { get; private set; } = Vector3.back;
    public float YawDegrees { get; private set; } = 180f;
    public bool HasAim { get; private set; } = true;
    public bool Locked { get; set; }

    public void ResetAim()
    {
        Intent = ShotIntent.Ground;
        Direction = ShotDirection.StraightDrive;
        ApplyDirection(0f, -1f);
        HasAim = true;
    }

    void Update()
    {
        if (!HumanControl || Locked)
        {
            return;
        }

        ReadInput();
    }

    public void ReadInput()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad pad = Gamepad.current;
        if (keyboard == null && pad == null)
        {
            return;
        }

        float x = 0f;
        float z = 0f;
        bool ctrl = false;
        bool shift = false;
        if (keyboard != null)
        {
            if (keyboard.leftArrowKey.isPressed)
            {
                x -= 1f;
            }

            if (keyboard.rightArrowKey.isPressed)
            {
                x += 1f;
            }

            if (keyboard.upArrowKey.isPressed)
            {
                z -= 1f;
            }

            if (keyboard.downArrowKey.isPressed)
            {
                z += 1f;
            }

            ctrl = keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed;
            shift = keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed;
        }

        if (pad != null)
        {
            Vector2 stick = pad.rightStick.ReadValue();
            if (stick.sqrMagnitude > 0.08f)
            {
                x += stick.x;
                z -= stick.y;
            }

            ctrl = ctrl || pad.leftShoulder.isPressed;
            shift = shift || pad.rightShoulder.isPressed;
        }

        Intent = shift ? ShotIntent.Lofted : ctrl ? ShotIntent.Defensive : ShotIntent.Ground;

        if (Mathf.Abs(x) < 0.01f && Mathf.Abs(z) < 0.01f)
        {
            return;
        }

        HasAim = true;
        // Arrow input is a world direction. Handedness only changes the
        // anatomical shot classification, never where the aiming sector points.
        ApplyDirection(x, z);
        Direction = Classify(LeftHanded ? -x : x, z);
    }

    public void SetDirection(ShotDirection direction, ShotIntent intent, bool leftHanded)
    {
        LeftHanded = leftHanded;
        Intent = intent;
        Direction = direction;
        HasAim = true;
        Vector3 local = LocalVector(direction);
        if (leftHanded)
        {
            local.x = -local.x;
        }

        ApplyDirection(local.x, local.z);
    }

    public static ShotDirection Classify(float x, float z)
    {
        float angle = Mathf.Atan2(x, -z) * Mathf.Rad2Deg;
        if (angle < 0f)
        {
            angle += 360f;
        }

        if (angle >= 337.5f || angle < 22.5f)
        {
            return ShotDirection.StraightDrive;
        }

        if (angle < 67.5f)
        {
            return ShotDirection.CoverDrive;
        }

        if (angle < 112.5f)
        {
            return ShotDirection.ExtraCoverDrive;
        }

        if (angle < 157.5f)
        {
            return ShotDirection.SquareCut;
        }

        if (angle < 202.5f)
        {
            return ShotDirection.LateCut;
        }

        if (angle < 247.5f)
        {
            return ShotDirection.LegGlance;
        }

        if (angle < 292.5f)
        {
            return ShotDirection.PullShot;
        }

        return ShotDirection.OnDrive;
    }

    public static Vector3 LocalVector(ShotDirection direction)
    {
        switch (direction)
        {
            case ShotDirection.CoverDrive:
                return new Vector3(0.7f, 0f, -0.7f);
            case ShotDirection.ExtraCoverDrive:
                return new Vector3(1f, 0f, 0f);
            case ShotDirection.SquareCut:
                return new Vector3(1f, 0f, 1f);
            case ShotDirection.LateCut:
                return new Vector3(0f, 0f, 1f);
            case ShotDirection.LegGlance:
                return new Vector3(-1f, 0f, 1f);
            case ShotDirection.PullShot:
                return new Vector3(-1f, 0f, 0f);
            case ShotDirection.OnDrive:
                return new Vector3(-1f, 0f, -1f);
            default:
                return new Vector3(0f, 0f, -1f);
        }
    }

    public static ShotKind ToLegacy(ShotDirection direction, ShotIntent intent)
    {
        if (intent == ShotIntent.Defensive)
        {
            return ShotKind.Defend;
        }

        if (direction == ShotDirection.PullShot || direction == ShotDirection.LegGlance)
        {
            return ShotKind.Pull;
        }

        if (direction == ShotDirection.SquareCut || direction == ShotDirection.LateCut || direction == ShotDirection.ExtraCoverDrive)
        {
            return ShotKind.Cut;
        }

        return ShotKind.Drive;
    }

    void ApplyDirection(float x, float z)
    {
        Vector3 flat = new Vector3(x, 0f, z);
        if (flat.sqrMagnitude < 0.0001f)
        {
            flat = Vector3.back;
        }

        WorldDirection = flat.normalized;
        YawDegrees = Mathf.Atan2(WorldDirection.x, WorldDirection.z) * Mathf.Rad2Deg;
    }
}
