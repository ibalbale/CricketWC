using UnityEngine;

public class BroadcastFollowCamera : MonoBehaviour
{
    public Transform Ball;
    public Vector3 RestPosition = new Vector3(1.8f, 3.8f, 16.6f);
    public Vector3 LookPoint = new Vector3(-0.35f, 1.15f, 6.2f);
    public float DeliveryFov = 46f;
    public float ShotFov = 58f;

    CricketBall cricketBall;
    Camera lens;

    void Awake()
    {
        lens = GetComponent<Camera>();
    }

    void LateUpdate()
    {
        if (Ball == null)
        {
            return;
        }

        if (cricketBall == null)
        {
            cricketBall = Ball.GetComponent<CricketBall>();
        }

        if (cricketBall != null && cricketBall.WasHit)
        {
            FollowShot();
            return;
        }

        FrameDelivery();
    }

    void FrameDelivery()
    {
        Vector3 focus = Ball.position;
        Vector3 desired = RestPosition + new Vector3(focus.x * 0.08f, 0f, Mathf.Clamp((focus.z + 8f) * 0.04f, -0.6f, 1.2f));
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-5f * Time.deltaTime));

        Vector3 lookPoint = Vector3.Lerp(LookPoint, focus + new Vector3(0f, 0.35f, 0.4f), 0.28f);
        lookPoint.y = Mathf.Max(0.55f, lookPoint.y);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookPoint - transform.position), 1f - Mathf.Exp(-7f * Time.deltaTime));
        SetFov(DeliveryFov, 6f);
    }

    void FollowShot()
    {
        Vector3 ballPosition = Ball.position;
        Vector3 velocity = cricketBall.Body != null ? cricketBall.Body.linearVelocity : Vector3.zero;
        Vector3 travel = velocity.sqrMagnitude > 0.4f ? velocity.normalized : transform.forward;
        Vector3 desired = ballPosition - travel * 11f + Vector3.up * (3.2f + ballPosition.y * 0.45f);
        desired.y = Mathf.Max(3.1f, desired.y);

        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-8f * Time.deltaTime));
        Vector3 lookPoint = ballPosition + Vector3.up * 0.15f;
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookPoint - transform.position), 1f - Mathf.Exp(-12f * Time.deltaTime));
        SetFov(ShotFov, 8f);
    }

    void SetFov(float target, float speed)
    {
        if (lens == null)
        {
            lens = GetComponent<Camera>();
        }

        if (lens != null)
        {
            lens.fieldOfView = Mathf.Lerp(lens.fieldOfView, target, 1f - Mathf.Exp(-speed * Time.deltaTime));
        }
    }
}
