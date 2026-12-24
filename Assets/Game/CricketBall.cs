using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class CricketBall : MonoBehaviour
{
    public Rigidbody Body { get; private set; }
    public bool HasBounced { get; private set; }
    public bool WasHit { get; private set; }
    public int BounceCount { get; private set; }

    SphereCollider sphere;
    TrailRenderer trail;

    void Awake()
    {
        Body = GetComponent<Rigidbody>();
        sphere = GetComponent<SphereCollider>();
        trail = GetComponent<TrailRenderer>();
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Body.interpolation = RigidbodyInterpolation.Interpolate;
        Body.mass = 0.16f;
        sphere.radius = 0.5f;
    }

    public void ResetBall(Vector3 position)
    {
        HasBounced = false;
        WasHit = false;
        BounceCount = 0;
        Body.isKinematic = false;
        Body.position = position;
        transform.position = position;
        Body.linearVelocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
        Physics.SyncTransforms();
        if (trail != null)
        {
            trail.Clear();
        }
    }

    public void Bowl(Vector3 velocity, Vector3 spin)
    {
        Body.isKinematic = false;
        Body.linearVelocity = velocity;
        Body.angularVelocity = spin;
    }

    public void Strike(Vector3 velocity)
    {
        WasHit = true;
        Body.linearVelocity = velocity;
        Body.angularVelocity = new Vector3(velocity.z, 0f, -velocity.x) * 0.4f;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponent<PitchSurface>() != null)
        {
            HasBounced = true;
            BounceCount++;
        }
    }
}
