using UnityEngine;
using UnityEngine.InputSystem;

public class BatterControl : MonoBehaviour
{
    public Transform Batter;
    public float Speed = 3.4f;
    public float MinX = -1.15f;
    public float MaxX = 1.15f;

    public ShotKind SelectedShot { get; private set; } = ShotKind.Drive;
    public bool HumanControl { get; set; } = true;
    public bool CanMove { get; set; } = true;
    public bool LegacyShotPressed { get; private set; }

    public void ResetStance()
    {
        if (Batter == null)
        {
            return;
        }

        Vector3 crease = PitchDimensions.BatterCrease + new Vector3(-0.7f, 0f, 0.05f);
        crease.y = 0f;
        Batter.position = crease;
        Batter.rotation = Quaternion.identity;
        SelectedShot = ShotKind.Drive;
    }

    public void Nudge(float deltaX)
    {
        if (Batter == null)
        {
            return;
        }

        Vector3 position = Batter.position;
        position.x = Mathf.Clamp(position.x + deltaX, MinX, MaxX);
        position.y = 0f;
        Batter.position = position;
    }

    public void SelectShot(ShotKind shot)
    {
        SelectedShot = shot;
    }

    void Update()
    {
        if (!HumanControl || !CanMove || Batter == null)
        {
            return;
        }

        float axis = ReadMoveAxis();
        if (Mathf.Abs(axis) > 0.01f)
        {
            Nudge(axis * Speed * Time.deltaTime);
        }
    }

    public bool ConsumeSwingPress()
    {
        if (!HumanControl)
        {
            return false;
        }

        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        bool space = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool south = pad != null && pad.buttonSouth.wasPressedThisFrame;
        ShotKind? shot = ReadShotRequest();
        LegacyShotPressed = shot.HasValue;
        if (shot.HasValue)
        {
            SelectedShot = shot.Value;
            return true;
        }

        return space || click || south;
    }

    static float ReadMoveAxis()
    {
        float axis = 0f;
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.aKey.isPressed)
            {
                axis -= 1f;
            }

            if (keyboard.dKey.isPressed)
            {
                axis += 1f;
            }
        }

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            axis += pad.leftStick.x.ReadValue();
        }

        return Mathf.Clamp(axis, -1f, 1f);
    }

    static ShotKind? ReadShotRequest()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard != null)
        {
            if (keyboard.digit1Key.wasPressedThisFrame || keyboard.numpad1Key.wasPressedThisFrame)
            {
                return ShotKind.Defend;
            }

            if (keyboard.digit2Key.wasPressedThisFrame || keyboard.numpad2Key.wasPressedThisFrame)
            {
                return ShotKind.Drive;
            }

            if (keyboard.digit3Key.wasPressedThisFrame || keyboard.numpad3Key.wasPressedThisFrame)
            {
                return ShotKind.Pull;
            }

            if (keyboard.digit4Key.wasPressedThisFrame || keyboard.numpad4Key.wasPressedThisFrame)
            {
                return ShotKind.Cut;
            }
        }

        Gamepad pad = Gamepad.current;
        if (pad != null)
        {
            if (pad.buttonWest.wasPressedThisFrame)
            {
                return ShotKind.Defend;
            }

            if (pad.buttonNorth.wasPressedThisFrame)
            {
                return ShotKind.Pull;
            }

            if (pad.buttonEast.wasPressedThisFrame)
            {
                return ShotKind.Cut;
            }
        }

        return null;
    }
}
