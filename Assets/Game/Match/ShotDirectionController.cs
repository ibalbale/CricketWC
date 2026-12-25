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

[DefaultExecutionOrder(-100)]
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
    public float AimDegreesPerSecond = 150f;
    // Broadcast camera looks along -Z, so screen-right corresponds to -X.
    public float ScreenRightSign = -1f;
    int lastInputFrame = -1;

    // Modifier arrows can move the batter without also steering the radar.
    public static bool MovementModifier(Keyboard keyboard) =>
        keyboard != null && (keyboard.leftAltKey.isPressed || keyboard.rightAltKey.isPressed);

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
        if (Locked || !HumanControl || lastInputFrame == Time.frameCount) return;
        lastInputFrame = Time.frameCount;
        Keyboard keyboard = Keyboard.current;
        Gamepad pad = Gamepad.current;
        bool ctrl = keyboard != null && (keyboard.leftCtrlKey.isPressed || keyboard.rightCtrlKey.isPressed);
        bool shift = keyboard != null && (keyboard.leftShiftKey.isPressed || keyboard.rightShiftKey.isPressed);
        ctrl |= pad != null && pad.leftShoulder.isPressed;
        shift |= pad != null && pad.rightShoulder.isPressed;
        ShotIntent modifier = shift ? ShotIntent.Lofted : ctrl ? ShotIntent.Defensive : ShotIntent.Ground;

        Vector2 direct = pad != null ? pad.rightStick.ReadValue() : Vector2.zero;
        if (direct.sqrMagnitude > 0.12f)
        {
            SetWorldAim(direct.x * ScreenRightSign, -direct.y, modifier);
            return;
        }
        if (pad != null)
        {
            direct = pad.dpad.ReadValue();
            if (direct.sqrMagnitude > 0.1f)
            {
                SetWorldAim(direct.x * ScreenRightSign, -direct.y, modifier);
                return;
            }
        }

        if (keyboard != null && !MovementModifier(keyboard))
        {
            // Numpad is an explicit eight-way alternative, including keyboards
            // which cannot register multiple arrow keys with Ctrl/Shift held.
            int nx = (keyboard.numpad9Key.isPressed || keyboard.numpad6Key.isPressed || keyboard.numpad3Key.isPressed ? 1 : 0)
                   - (keyboard.numpad7Key.isPressed || keyboard.numpad4Key.isPressed || keyboard.numpad1Key.isPressed ? 1 : 0);
            int nz = (keyboard.numpad1Key.isPressed || keyboard.numpad2Key.isPressed || keyboard.numpad3Key.isPressed ? 1 : 0)
                   - (keyboard.numpad7Key.isPressed || keyboard.numpad8Key.isPressed || keyboard.numpad9Key.isPressed ? 1 : 0);
            if (nx != 0 || nz != 0)
            {
                SetWorldAim(nx * ScreenRightSign, nz, modifier);
                return;
            }

            int x = (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);
            int z = (keyboard.downArrowKey.isPressed ? 1 : 0) - (keyboard.upArrowKey.isPressed ? 1 : 0);
            if (z != 0)
            {
                // Up/down and their diagonals select a precise direction.
                SetWorldAim(x * ScreenRightSign, z, modifier);
                return;
            }
            if (x != 0)
            {
                // Holding left/right rotates through the full 360 degrees,
                // rather than selecting only two additional cardinal axes.
                RotateAim(x * ScreenRightSign, Time.deltaTime, modifier);
                return;
            }
        }
        // Selecting a modifier alone works too. Releasing the keys retains
        // the chosen shot, so the player can aim before pressing Space.
        if (ctrl || shift) Intent = modifier;
        else if (keyboard != null && keyboard.gKey.wasPressedThisFrame) Intent = ShotIntent.Ground;
    }

    public void SetWorldAim(float x, float z, ShotIntent intent)
    {
        if (x*x + z*z < 0.0001f) return;
        Intent = intent;
        HasAim = true;
        ApplyDirection(x, z);
        Direction = Classify(LeftHanded ? -x : x, z);
    }

    public void RotateAim(float right, float deltaTime, ShotIntent intent)
    {
        float yaw = (YawDegrees - right * AimDegreesPerSecond * Mathf.Max(0f, deltaTime)) * Mathf.Deg2Rad;
        SetWorldAim(Mathf.Sin(yaw), Mathf.Cos(yaw), intent);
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
