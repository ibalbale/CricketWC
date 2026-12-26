using UnityEngine;

[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(SphereCollider))]
[DefaultExecutionOrder(350)]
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
    Transform heldSocket;
    public bool Visible { get; private set; } = true;
    public Transform OwnerSocket => heldSocket;
    public DeliveryKind DeliveryStyle { get; set; }
    public float SwingAcceleration { get; set; }
    bool pitchTurnApplied;
    public bool DeliveryFlight => !Body.isKinematic && !WasHit && !ThrownByFielder;
    void SetVisible(bool visible)
    {
        Visible = visible;
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            renderer.enabled = visible && !(renderer is TrailRenderer);
    }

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
        heldSocket = null;
        SetVisible(true);
        pitchTurnApplied = false;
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
        heldSocket = null;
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

    public void HideDeadBall()
    {
        FreezeDeadBall();
        SetVisible(false);
    }

    public void Bowl(Vector3 velocity, Vector3 spin)
    {
        heldSocket = null;
        IsHeld = false;
        SetVisible(true);
        Body.isKinematic = false;
        if (sphere != null) sphere.enabled = true;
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
        var socket = BallGrip.FindOrCreate(holder);
        if (socket != null) HoldAt(socket);
        else HideDeadBall();
    }

    public void HoldAt(Transform socket)
    {
        if (socket == null) { HideDeadBall(); return; }
        FreezeDeadBall();
        heldSocket = socket;
        IsHeld = true;
        SetVisible(true);
        transform.SetPositionAndRotation(socket.position, socket.rotation);
        Body.position = socket.position;
    }

    public void ReleaseThrow(Vector3 velocity)
    {
        IsHeld = false;
        heldSocket = null;
        ThrownByFielder = true;
        HasBounced = false;
        SetVisible(true);
        if (sphere != null) sphere.enabled = true;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
        transform.SetParent(null, true);
        Body.isKinematic = false;
        Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        Body.linearVelocity = velocity;
        Body.angularVelocity = Vector3.zero;
    }

    void LateUpdate()
    {
        if (IsHeld && heldSocket != null)
        {
            transform.SetPositionAndRotation(heldSocket.position, heldSocket.rotation);
            Body.position = heldSocket.position;
        }
    }

    void FixedUpdate()
    {
        if (Body != null && DeliveryFlight && !HasBounced)
        {
            // Gentle pre-bounce lateral swing; speed dependent aerodynamic drag.
            Vector3 v = Body.linearVelocity;
            Body.AddForce(Vector3.right * SwingAcceleration - .0016f * v.magnitude * v, ForceMode.Acceleration);
        }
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
            bool first = !HasBounced;
            HasBounced = true;
            BounceCount++;
            if (first && DeliveryFlight && !pitchTurnApplied)
            {
                pitchTurnApplied = true;
                float turn = DeliveryStyle == DeliveryKind.OffSpin ? 1.25f :
                    DeliveryStyle == DeliveryKind.LegSpin ? -1.45f : SwingAcceleration * .30f;
                Vector3 v = Body.linearVelocity;
                v.x += turn;
                Body.linearVelocity = v;
            }
            if (WasHit)
            {
                HasBouncedAfterHit = true;
            }
        }
    }
}
