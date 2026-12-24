using UnityEngine;

public class BoundaryDetector : MonoBehaviour
{
    public CricketBall Ball;
    public BallPrototypeDirector Director;
    public float Radius = PitchDimensions.OutfieldRadius;

    Vector3 previous;
    bool armed;
    bool scored;

    public bool Scored => scored;

    public void ResetDelivery()
    {
        armed = false;
        scored = false;
        previous = Ball != null ? Ball.transform.position : Vector3.zero;
    }

    public void Arm()
    {
        armed = true;
        scored = false;
        previous = Ball != null ? Ball.transform.position : Vector3.zero;
    }

    void LateUpdate()
    {
        if (!armed || scored || Ball == null || Director == null || !Director.BallInPlay || Ball.IsHeld || !Ball.WasHit)
        {
            if (Ball != null)
            {
                previous = Ball.transform.position;
            }

            return;
        }

        Vector3 current = Ball.transform.position;
        if (CrossedRope(previous, current, Radius))
        {
            bool six = !Ball.HasBouncedAfterHit;
            scored = true;
            armed = false;
            Director.NotifyBoundary(six ? 6 : 4, six ? "SIX" : "FOUR");
        }

        previous = current;
    }

    public static bool CrossedRope(Vector3 from, Vector3 to, float radius)
    {
        float fromR = FlatRadius(from);
        float toR = FlatRadius(to);
        if (toR >= radius)
        {
            return true;
        }

        Vector3 delta = to - from;
        delta.y = 0f;
        float a = delta.sqrMagnitude;
        if (a < 0.000001f)
        {
            return fromR >= radius;
        }

        Vector3 origin = new Vector3(from.x, 0f, from.z);
        float b = 2f * Vector3.Dot(origin, delta);
        float c = origin.sqrMagnitude - radius * radius;
        float discriminant = b * b - 4f * a * c;
        if (discriminant < 0f)
        {
            return false;
        }

        float sqrt = Mathf.Sqrt(discriminant);
        float t0 = (-b - sqrt) / (2f * a);
        float t1 = (-b + sqrt) / (2f * a);
        return (t0 >= 0f && t0 <= 1f) || (t1 >= 0f && t1 <= 1f);
    }

    public static string Classify(bool bouncedAfterHit)
    {
        return bouncedAfterHit ? "FOUR" : "SIX";
    }

    static float FlatRadius(Vector3 point)
    {
        return Mathf.Sqrt(point.x * point.x + point.z * point.z);
    }
}
