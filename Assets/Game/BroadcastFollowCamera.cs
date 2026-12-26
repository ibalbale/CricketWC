using UnityEngine;

[DefaultExecutionOrder(410)]
public class BroadcastFollowCamera : MonoBehaviour
{
    public Transform Ball;
    public Transform Batter;
    public BallPrototypeDirector Director;
    public Vector3 RestPosition = new Vector3(1.8f, 3.8f, 16.6f);
    public Vector3 LookPoint = new Vector3(-0.35f, 1.15f, 6.2f);
    public float DeliveryFov = 46f;
    public float ShotFov = 58f;

    Camera lens;

    void Awake() { lens = GetComponent<Camera>(); }

    void LateUpdate()
    {
        if (Director != null && Director.Replay != null && Director.Replay.Playing) return;
        // Only chase the ball while the match says it is actually in play.
        if (Director != null && Director.BallInPlay && Ball != null)
        {
            FollowShot();
            return;
        }
        FrameDelivery(Director != null && Director.DeliveryLive);
    }

    public void FrameDelivery(bool live, bool snap = false)
    {
        Vector3 batter = Batter != null && Batter.gameObject.activeInHierarchy
            ? Batter.position : PitchDimensions.BatterCrease;
        // Remain near the crease even if the dead ball rolls into the field.
        float x = Mathf.Clamp(batter.x, -1.5f, 1.5f);
        Vector3 desired = RestPosition + new Vector3(x * 0.45f, 0f, 0f);
        Vector3 focus = LookPoint + new Vector3(x * 0.45f, 0f, 0f);
        if (live && Ball != null)
        {
            Vector3 tracked = Ball.position;
            tracked.x = Mathf.Clamp(tracked.x, -2f, 2f);
            tracked.z = Mathf.Clamp(tracked.z, -4f, PitchDimensions.BatterCrease.z);
            tracked.y = Mathf.Clamp(tracked.y, 0.6f, 2f);
            focus = Vector3.Lerp(focus, tracked, 0.18f);
        }
        Blend(desired, focus, DeliveryFov, snap);
    }

    void FollowShot()
    {
        Vector3 ball = Ball.position;
        Vector3 velocity = Director.Ball.Body != null ? Director.Ball.Body.linearVelocity : Vector3.zero;
        Vector3 travel = new Vector3(velocity.x, 0f, velocity.z);
        if (travel.sqrMagnitude < 0.2f) travel = Vector3.forward;
        travel.Normalize();
        Vector3 desired = ball - travel * 11f + Vector3.up * (3.2f + Mathf.Max(0f, ball.y) * 0.45f);
        desired.y = Mathf.Max(3.1f, desired.y);
        Blend(desired, ball + Vector3.up * 0.15f, ShotFov, false);
    }

    void Blend(Vector3 position, Vector3 focus, float fov, bool snap)
    {
        float amount = snap ? 1f : 1f - Mathf.Exp(-8f * Time.deltaTime);
        transform.position = Vector3.Lerp(transform.position, position, amount);
        Vector3 look = focus - transform.position;
        if (look.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), amount);
        if (lens != null) lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, fov, amount);
    }
}
