using UnityEngine;

public enum BatContactKind
{
    Miss,
    Edge,
    Middle
}

[DefaultExecutionOrder(250)]
public class BatSwing : MonoBehaviour
{
    public Transform BatVisual;
    public BoxCollider HitBox;
    public PlayerFigure Figure;
    public CricketPlayerAnimationController Animation;
    public float SwingSeconds = 0.65f;
    public float AssistanceTolerance = 0.10f;
    public ShotDirection LastDirection { get; private set; } = ShotDirection.StraightDrive;
    public ShotIntent LastIntent { get; private set; } = ShotIntent.Ground;
    public Vector3 LastAim { get; private set; } = Vector3.back;
    public BatContactKind LastContact { get; private set; } = BatContactKind.Miss;

    public bool IsSwinging { get; private set; }
    public float LastSwingQuality { get; private set; }
    public ShotKind LastShot { get; private set; } = ShotKind.Drive;

    float swingUntil;
    float swingStarted;
    Quaternion restRotation;
    BallPrototypeDirector director;
    Transform blade;
    Vector3 previousBase;
    Vector3 previousTip;
    Vector3 previousBall;
    bool tracking;

    void Start()
    {
        restRotation = BatVisual != null ? BatVisual.localRotation : Quaternion.identity;
        if (HitBox != null)
        {
            HitBox.enabled = false;
        }
    }

    public void Bind(BallPrototypeDirector owner)
    {
        director = owner;
    }

    public void TrySwing(float quality)
    {
        TrySwing(quality, SwingSeconds);
    }

    public void TrySwing(float quality, float durationSeconds)
    {
        TrySwing(quality, durationSeconds, LastShot);
    }

    public void TrySwing(float quality, float durationSeconds, ShotKind shot)
    {
        ShotDirectionController aim = director != null ? director.ShotDirection : null;
        TrySwing(quality, durationSeconds, shot, aim != null ? aim.Direction : ShotDirection.StraightDrive,
            aim != null ? aim.Intent : ShotIntent.Ground, aim != null ? aim.WorldDirection : Vector3.back);
    }

    public void TrySwing(float quality, float durationSeconds, ShotKind shot, ShotDirection direction, ShotIntent intent, Vector3 aim)
    {
        if (IsSwinging)
        {
            return;
        }

        IsSwinging = true;
        LastSwingQuality = quality;
        LastShot = shot;
        LastDirection = direction;
        LastIntent = intent;
        LastAim = aim.sqrMagnitude > 0.01f ? aim.normalized : Vector3.back;
        LastContact = BatContactKind.Miss;
        swingStarted = Time.time;
        float duration = durationSeconds;
        V11BatterMotion motion = Animation != null ? Animation.GetComponent<V11BatterMotion>() : null;
        if (motion != null && motion.Ready)
        {
            duration = motion.ActiveLength > 0.1f ? motion.ActiveLength : durationSeconds;
        }

        SwingSeconds = duration;
        swingUntil = swingStarted + Mathf.Max(0.05f, duration);
        tracking = false;
        if (HitBox != null)
        {
            HitBox.enabled = motion == null || !motion.Ready;
        }

        if (Figure != null)
        {
            Figure.PlayShot(shot, duration);
        }

        if (Animation != null)
        {
            Animation.PlayShot(direction, intent, duration);
        }

        if (motion != null && motion.Ready)
        {
            SwingSeconds = Mathf.Max(0.2f, motion.ActiveLength);
            swingUntil = swingStarted + SwingSeconds;
        }
    }

    void LateUpdate()
    {
        if (!IsSwinging)
        {
            return;
        }

        float duration = Mathf.Max(0.05f, swingUntil - swingStarted);
        float t = 1f - Mathf.Clamp01((swingUntil - Time.time) / duration);
        V11BatterMotion motion = Animation != null ? Animation.GetComponent<V11BatterMotion>() : null;
        bool authored = motion != null && motion.Ready;
        if (!authored && BatVisual != null && BatVisual.gameObject.activeInHierarchy)
        {
            BatVisual.localRotation = restRotation * SwingPose(LastShot, t);
        }

        if (authored)
        {
            TrackBlade(motion);
        }

        if (Time.time >= swingUntil)
        {
            IsSwinging = false;
            tracking = false;
            if (HitBox != null)
            {
                HitBox.enabled = false;
            }

            if (!authored && BatVisual != null)
            {
                BatVisual.localRotation = restRotation;
            }
        }
    }

    void TrackBlade(V11BatterMotion motion)
    {
        if (director == null || director.Ball == null || director.Ball.WasHit)
        {
            return;
        }

        if (blade == null)
        {
            blade = FindBlade();
        }

        if (blade == null)
        {
            return;
        }

        Vector3 tip;
        Vector3 basis;
        BladeSegment(out basis, out tip);
        Vector3 ball = director.Ball.transform.position;
        if (!tracking)
        {
            previousBase = basis;
            previousTip = tip;
            previousBall = ball;
            tracking = true;
            return;
        }

        float phase = motion.NormalizedTime;
        bool contactWindow = phase >= 0.34f && phase <= 0.62f;
        if (contactWindow)
        {
            float radius = PitchDimensions.BallRadius + 0.035f + Mathf.Max(0f, AssistanceTolerance);
            float distance = SweptDistance(previousBall, ball, previousBase, previousTip, basis, tip);
            if (distance <= radius)
            {
                float axis = DistanceToSegment(ball, basis, tip);
                LastContact = axis <= 0.045f ? BatContactKind.Middle : BatContactKind.Edge;
                float contactQuality = LastContact == BatContactKind.Middle ? LastSwingQuality : LastSwingQuality * 0.55f;
                director.NotifyBatContact(director.Ball, contactQuality, LastContact);
            }
        }

        previousBase = basis;
        previousTip = tip;
        previousBall = ball;
    }

    Transform FindBlade()
    {
        if (Animation == null)
        {
            return null;
        }

        Transform[] children = Animation.GetComponentsInChildren<Transform>(true);
        Transform mesh = null;
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i].name == "Bat_Mesh")
            {
                return children[i];
            }

            if (children[i].name == "BatController" || children[i].name == "Bat")
            {
                mesh = children[i];
            }
        }

        return mesh;
    }

    void BladeSegment(out Vector3 basis, out Vector3 tip)
    {
        Renderer renderer = blade.GetComponent<Renderer>();
        if (renderer == null)
        {
            renderer = blade.GetComponentInChildren<Renderer>();
        }

        if (renderer != null)
        {
            Bounds bounds = renderer.bounds;
            Vector3 center = bounds.center;
            Vector3 axis = bounds.size.y >= bounds.size.x && bounds.size.y >= bounds.size.z ? Vector3.up
                : bounds.size.z >= bounds.size.x ? blade.forward : blade.right;
            float half = Mathf.Max(bounds.extents.x, Mathf.Max(bounds.extents.y, bounds.extents.z));
            basis = center - axis * half * 0.15f;
            tip = center + axis * half;
            return;
        }

        basis = blade.position;
        tip = blade.position + blade.up * 0.55f;
    }

    public void NotifyTrigger(Collider other)
    {
        V11BatterMotion motion = Animation != null ? Animation.GetComponent<V11BatterMotion>() : null;
        if (motion != null && motion.Ready)
        {
            return;
        }

        CricketBall ball = other.GetComponent<CricketBall>();
        if (ball == null || director == null || !IsSwinging)
        {
            return;
        }

        LastContact = BatContactKind.Middle;
        director.NotifyBatContact(ball, LastSwingQuality, LastContact);
    }

    static float SweptDistance(Vector3 ballFrom, Vector3 ballTo, Vector3 baseFrom, Vector3 tipFrom, Vector3 baseTo, Vector3 tipTo)
    {
        float best = float.PositiveInfinity;
        for (int i = 0; i <= 4; i++)
        {
            float t = i / 4f;
            Vector3 ball = Vector3.Lerp(ballFrom, ballTo, t);
            Vector3 basis = Vector3.Lerp(baseFrom, baseTo, t);
            Vector3 tip = Vector3.Lerp(tipFrom, tipTo, t);
            best = Mathf.Min(best, DistanceToSegment(ball, basis, tip));
        }

        return best;
    }

    static float DistanceToSegment(Vector3 point, Vector3 a, Vector3 b)
    {
        Vector3 ab = b - a;
        float length = ab.sqrMagnitude;
        if (length < 0.0001f)
        {
            return Vector3.Distance(point, a);
        }

        float t = Mathf.Clamp01(Vector3.Dot(point - a, ab) / length);
        return Vector3.Distance(point, a + ab * t);
    }

    static Quaternion SwingPose(ShotKind shot, float t)
    {
        switch (shot)
        {
            case ShotKind.Defend:
                return Quaternion.Euler(Mathf.Lerp(-8f, 12f, t), Mathf.Lerp(-18f, 8f, t), 8f);
            case ShotKind.Pull:
                return Quaternion.Euler(0f, Mathf.Lerp(-20f, 95f, t), 28f);
            case ShotKind.Cut:
                return Quaternion.Euler(0f, Mathf.Lerp(-95f, -10f, t), 22f);
            default:
                return Quaternion.Euler(0f, Mathf.Lerp(-70f, 50f, t), 18f);
        }
    }
}
