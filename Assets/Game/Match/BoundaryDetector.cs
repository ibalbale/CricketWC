using UnityEngine;

public class BoundaryDetector : MonoBehaviour
{
    public CricketBall Ball;
    public BallPrototypeDirector Director;
    public float Radius = PitchDimensions.OutfieldRadius;
    public float RadiusX = StrikeParkVenue.BoundaryRadiusX;
    public float RadiusZ = StrikeParkVenue.BoundaryRadiusZ;
    public bool UseEllipse = true;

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
        if (UseEllipse ? CrossedEllipse(previous, current, RadiusX, RadiusZ) : CrossedRope(previous, current, Radius))
        {
            bool six = !Ball.HasBouncedAfterHit && !Ball.ThrownByFielder;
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

    public static bool CrossedEllipse(Vector3 from, Vector3 to, float radiusX, float radiusZ)
    {
        if (OutsideEllipse(to, radiusX, radiusZ))
        {
            return true;
        }

        Vector3 delta = to - from;
        delta.y = 0f;
        float x = from.x / radiusX;
        float z = from.z / radiusZ;
        float dx = delta.x / radiusX;
        float dz = delta.z / radiusZ;
        float a = dx * dx + dz * dz;
        if (a < 0.000001f)
        {
            return OutsideEllipse(from, radiusX, radiusZ);
        }

        float b = 2f * (x * dx + z * dz);
        float c = x * x + z * z - 1f;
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

    public static bool OutsideEllipse(Vector3 point, float radiusX, float radiusZ)
    {
        float x = point.x / radiusX;
        float z = point.z / radiusZ;
        return x * x + z * z >= 1f;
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
