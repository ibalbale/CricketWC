using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(-90)]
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
    public float DefaultX = -0.7f;
    public float ScreenRightSign = -1f;
    float stanceX = -0.7f;
    float stanceZ;
    public float StanceX => stanceX;
    public BallPrototypeDirector Director;

    public void ResetStance()
    {
        if (Batter == null)
        {
            return;
        }

        Vector3 crease = PitchDimensions.BatterCrease + new Vector3(stanceX, 0f, 0.05f + stanceZ);
        crease.y = 0f;
        Batter.position = crease;
        Batter.rotation = Quaternion.identity;
        SelectedShot = ShotKind.Drive;
    }

    public void ResetChosenPosition()
    {
        stanceX = Mathf.Clamp(DefaultX, MinX, MaxX);
        stanceZ = 0;
        ResetStance();
    }

    public void Nudge(float deltaX)
    {
        if (Batter == null)
        {
            return;
        }

        Vector3 position = Batter.position;
        stanceX = Mathf.Clamp(stanceX + deltaX, MinX, MaxX);
        position.x = stanceX;
        position.y = 0f;
        Batter.position = position;
    }

    public void SelectShot(ShotKind shot)
    {
        SelectedShot = shot;
    }

    void Update()
    {
        if (!HumanControl || !(Director != null ? Director.CanMoveBatter : CanMove) || Batter == null)
        {
            return;
        }

        var keyboard = Keyboard.current;
        if (keyboard != null)
        {
            float longitudinal = (keyboard.sKey.isPressed ? 1f : 0f) - (keyboard.wKey.isPressed ? 1f : 0f);
            if (Mathf.Abs(longitudinal) > .01f)
            {
                stanceZ = Mathf.Clamp(stanceZ + longitudinal * 1.3f * Time.deltaTime, -.55f, .45f);
                Vector3 p = Batter.position; p.z = PitchDimensions.BatterCrease.z + .05f + stanceZ; Batter.position = p;
            }
        }
        float axis = ReadMoveAxis();
        if (Mathf.Abs(axis) > 0.01f)
        {
            Nudge(axis * ScreenRightSign * Speed * Time.deltaTime);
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
            if (keyboard.aKey.isPressed || keyboard.jKey.isPressed ||
                (ShotDirectionController.MovementModifier(keyboard) && keyboard.leftArrowKey.isPressed))
            {
                axis -= 1f;
            }

            if (keyboard.dKey.isPressed || keyboard.lKey.isPressed ||
                (ShotDirectionController.MovementModifier(keyboard) && keyboard.rightArrowKey.isPressed))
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
            if (keyboard.digit1Key.wasPressedThisFrame)
            {
                return ShotKind.Defend;
            }

            if (keyboard.digit2Key.wasPressedThisFrame)
            {
                return ShotKind.Drive;
            }

            if (keyboard.digit3Key.wasPressedThisFrame)
            {
                return ShotKind.Pull;
            }

            if (keyboard.digit4Key.wasPressedThisFrame)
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
