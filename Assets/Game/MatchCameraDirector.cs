using UnityEngine;
using UnityEngine.InputSystem;

public class MatchCameraDirector : MonoBehaviour
{
    public Transform Ball;
    public Transform Batter;
    public BroadcastFollowCamera Broadcast;
    public MatchCameraMode Mode { get; private set; } = MatchCameraMode.Broadcast;

    Camera lens;
    CricketBall cricketBall;

    void Awake()
    {
        lens = GetComponent<Camera>();
        if (Broadcast == null)
        {
            Broadcast = GetComponent<BroadcastFollowCamera>();
        }
    }

    public void SetMode(MatchCameraMode mode)
    {
        Mode = mode;
        if (Broadcast != null)
        {
            Broadcast.enabled = mode == MatchCameraMode.Broadcast;
        }
    }

    public void Cycle()
    {
        int next = ((int)Mode + 1) % 3;
        SetMode((MatchCameraMode)next);
    }

    void LateUpdate()
    {
        if (WasCyclePressed())
        {
            Cycle();
        }

        if (Mode == MatchCameraMode.Broadcast)
        {
            if (Broadcast != null && !Broadcast.enabled)
            {
                Broadcast.enabled = true;
            }

            return;
        }

        if (Broadcast != null)
        {
            Broadcast.enabled = false;
        }

        if (Ball == null)
        {
            return;
        }

        if (cricketBall == null)
        {
            cricketBall = Ball.GetComponent<CricketBall>();
        }

        if (Mode == MatchCameraMode.Batter)
        {
            FrameBatter();
            return;
        }

        FrameBowler();
    }

    void FrameBatter()
    {
        Vector3 batterPosition = Batter != null ? Batter.position : PitchDimensions.BatterCrease;
        Vector3 desired = new Vector3(batterPosition.x + 0.35f, 2.15f, batterPosition.z + 3.4f);
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-8f * Time.deltaTime));
        Vector3 look = Ball.position;
        if (cricketBall != null && cricketBall.WasHit)
        {
            look = Ball.position + Vector3.up * 0.1f;
        }
        else
        {
            look = Vector3.Lerp(Ball.position, PitchDimensions.BowlerRelease, 0.18f);
        }

        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look - transform.position), 1f - Mathf.Exp(-10f * Time.deltaTime));
        SetFov(52f);
    }

    void FrameBowler()
    {
        bool released = cricketBall != null && cricketBall.Body != null && cricketBall.Body.linearVelocity.sqrMagnitude > 4f && !cricketBall.WasHit && Ball.position.z > PitchDimensions.BowlerRelease.z + 0.8f;
        if (released)
        {
            SetMode(MatchCameraMode.Broadcast);
            return;
        }

        Vector3 desired = PitchDimensions.BowlerRelease + new Vector3(0.9f, 0.55f, -2.4f);
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-7f * Time.deltaTime));
        Vector3 look = Batter != null ? Batter.position + Vector3.up * 0.2f : PitchDimensions.BatterStumps + Vector3.up;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look - transform.position), 1f - Mathf.Exp(-9f * Time.deltaTime));
        SetFov(48f);
    }

    void SetFov(float target)
    {
        if (lens == null)
        {
            lens = GetComponent<Camera>();
        }

        if (lens != null)
        {
            lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, target, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
    }

    static bool WasCyclePressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad pad = Gamepad.current;
        bool key = keyboard != null && keyboard.cKey.wasPressedThisFrame;
        bool bumper = pad != null && pad.rightShoulder.wasPressedThisFrame;
        return key || bumper;
    }
}
