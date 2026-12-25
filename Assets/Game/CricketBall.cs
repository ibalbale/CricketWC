using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
public class CricketBall : MonoBehaviour
{
    public Rigidbody Body { get; private set; }
    public bool HasBounced { get; private set; }
    public bool WasHit { get; private set; }
    public bool HasBouncedAfterHit { get; private set; }
    public bool IsHeld { get; private set; }
    public bool ThrownByFielder { get; private set; }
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
        HasBouncedAfterHit = false;
        IsHeld = false;
        ThrownByFielder = false;
        BounceCount = 0;
        transform.SetParent(null, true);
        Body.isKinematic = false;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        if (sphere != null) sphere.enabled = true;
        Body.position = position;
        transform.position = position;
        Body.linearVelocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
        Physics.SyncTransforms();
        if (trail == null) trail = GetComponent<TrailRenderer>();
        if (trail != null)
        {
            trail.Clear();
            trail.emitting = true;
        }
    }

    public void FreezeDeadBall()
    {
        IsHeld = false;
        transform.SetParent(null, true);
        if (!Body.isKinematic)
        {
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
        }
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        Body.isKinematic = true;
        if (sphere != null) sphere.enabled = false;
        if (trail == null) trail = GetComponent<TrailRenderer>();
        if (trail != null) { trail.emitting = false; trail.Clear(); }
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
        HasBouncedAfterHit = false;
        IsHeld = false;
        ThrownByFielder = false;
        transform.SetParent(null, true);
        Body.isKinematic = false;
        Body.linearVelocity = velocity;
        Body.angularVelocity = new Vector3(velocity.z, 0f, -velocity.x) * 0.4f;
    }

    public void Hold(Transform holder)
    {
        IsHeld = true;
        Body.linearVelocity = Vector3.zero;
        Body.angularVelocity = Vector3.zero;
        Body.isKinematic = true;
        transform.SetParent(holder, true);
        transform.position = holder.position + Vector3.up * 1.15f + holder.forward * 0.25f;
    }

    public void ReleaseThrow(Vector3 velocity)
    {
        IsHeld = false;
        ThrownByFielder = true;
        HasBounced = false;
        transform.SetParent(null, true);
        Body.isKinematic = false;
        Body.linearVelocity = velocity;
        Body.angularVelocity = Vector3.zero;
    }

    void LateUpdate()
    {
        if (IsHeld && transform.parent != null)
        {
            transform.position = transform.parent.position + Vector3.up * 1.15f + transform.parent.forward * 0.25f;
        }
    }

    void FixedUpdate()
    {
        if (IsHeld || Body == null || Body.isKinematic || !HasBouncedAfterHit || ThrownByFielder || transform.position.y > PitchDimensions.BallRadius + 0.12f)
        {
            return;
        }

        Vector3 velocity = Body.linearVelocity;
        Vector3 flat = new Vector3(velocity.x, 0f, velocity.z);
        flat = Vector3.MoveTowards(flat, Vector3.zero, 2.2f * Time.fixedDeltaTime);
        velocity.x = flat.x;
        velocity.z = flat.z;
        Body.linearVelocity = velocity;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.collider.GetComponent<PitchSurface>() != null)
        {
            HasBounced = true;
            BounceCount++;
            if (WasHit)
            {
                HasBouncedAfterHit = true;
            }
        }
    }
}
