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
    public float AssistanceTolerance = 0.18f;
    public bool EnableTimingAssist = true;
    public float ContactBatSpeed { get; private set; }
    public ShotDirection LastDirection { get; private set; } = ShotDirection.StraightDrive;
    public ShotIntent LastIntent { get; private set; } = ShotIntent.Ground;
    public Vector3 LastAim { get; private set; } = Vector3.back;
    public BatContactKind LastContact { get; private set; } = BatContactKind.Miss;

    public bool IsSwinging { get; private set; }
    public float LastSwingQuality { get; private set; }
    public ShotKind LastShot { get; private set; } = ShotKind.Drive;

    float swingUntil;
    float swingStarted;
    Quaternion restRotation = Quaternion.identity;
    bool restCached;
    BallPrototypeDirector director;
    Vector3 previousBase;
    Vector3 previousTip;
    Vector3 previousBall;
    bool tracking;

    void Start()
    {
        CacheRestRotation();
        if (HitBox != null)
        {
            HitBox.enabled = false;
        }
    }

    public V11BatterMotion Motion => Animation != null ? Animation.GetComponent<V11BatterMotion>() : null;

    public float DurationFor(ShotDirection direction, ShotIntent intent)
    {
        V11BatterMotion motion = Motion;
        return motion != null && motion.Ready ? motion.LengthFor(direction, intent) : SwingSeconds;
    }

    public float ContactPhaseFor(ShotDirection direction, ShotIntent intent) =>
        Motion != null && Motion.Ready ? V11BatterMotion.ContactPhaseFor(V11BatterMotion.ClipFor(direction, intent)) : 0.46f;

    public Vector3 ContactCenterFor(ShotDirection direction, ShotIntent intent)
    {
        if (Motion != null && Motion.Ready && Motion.TryGetContactCenter(direction, intent, out Vector3 center))
            return center;
        return transform.position + new Vector3(0.45f, 0.65f, 0.35f);
    }

    void CacheRestRotation()
    {
        if (restCached || BatVisual == null) return;
        restRotation = BatVisual.localRotation;
        restCached = true;
    }

    public void ResetSwing()
    {
        CacheRestRotation();
        IsSwinging = false;
        tracking = false;
        if (HitBox != null) HitBox.enabled = false;
        if (BatVisual != null && BatVisual.gameObject.activeInHierarchy) BatVisual.localRotation = restRotation;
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
        ContactBatSpeed = 0;
        swingStarted = Time.time;
        float duration = durationSeconds;
        V11BatterMotion motion = Animation != null ? Animation.GetComponent<V11BatterMotion>() : null;
        if (motion != null && motion.Ready)
        {
            duration = motion.LengthFor(direction, intent);
        }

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
            swingUntil = swingStarted + Mathf.Max(0.2f, motion.ActiveLength);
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
        if (director == null || director.Ball == null || !director.DeliveryLive || director.Ball.WasHit)
        {
            return;
        }

        if (!motion.TryGetBladeSegment(out Vector3 basis, out Vector3 tip)) return;
        Vector3 ball = director.Ball.transform.position;
        if (!tracking)
        {
            previousBase = basis;
            previousTip = tip;
            previousBall = ball;
            tracking = true;
            return;
        }

        float phase = Mathf.Clamp01((Time.time - swingStarted) / Mathf.Max(0.05f, swingUntil - swingStarted));
        float expected = ContactPhaseFor(LastDirection, LastIntent);
        bool contactWindow = phase >= expected - 0.21f && phase <= expected + 0.24f;
        if (contactWindow)
        {
            ContactBatSpeed = Vector3.Distance((previousBase + previousTip)*.5f, (basis+tip)*.5f) /
                Mathf.Max(.001f, Time.deltaTime);
            float radius = PitchDimensions.BallRadius + 0.055f;
            float distance = SweptDistance(previousBall, ball, previousBase, previousTip, basis, tip);
            if (distance <= radius + (EnableTimingAssist ? Mathf.Max(0f, AssistanceTolerance) : .015f))
            {
                LastContact = distance <= radius + (EnableTimingAssist ? AssistanceTolerance * .65f : 0f)
                    ? BatContactKind.Middle : BatContactKind.Edge;
                director.NotifyBatContact(director.Ball, LastSwingQuality, LastContact);
            }
            // On the default assisted setting, a well-timed ball passing
            // through a small reachable corridor of the authored contact
            // pose may connect. No hit just for pressing Space.
            else if (EnableTimingAssist && LastSwingQuality >= 0.35f &&
                motion.TryGetContactCenter(LastDirection, LastIntent, out Vector3 target) &&
                TryContactCorridor(previousBall, ball, target, 0.33f, 0.46f))
            {
                LastContact = LastSwingQuality >= 0.65f ? BatContactKind.Middle : BatContactKind.Edge;
                director.NotifyBatContact(director.Ball, LastSwingQuality, LastContact);
            }
        }

        previousBase = basis;
        previousTip = tip;
        previousBall = ball;
    }

    public static bool TryContactCorridor(Vector3 from, Vector3 to, Vector3 target, float lateral, float vertical)
    {
        // Incoming ball must actually cross the contact plane, not merely
        // have a convenient screen position.
        if (to.z <= from.z || target.z < from.z || target.z > to.z) return false;
        float t = (target.z - from.z) / (to.z - from.z);
        Vector3 contact = Vector3.Lerp(from, to, t);
        return Mathf.Abs(contact.x - target.x) <= lateral && Mathf.Abs(contact.y - target.y) <= vertical;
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
        for (int i = 0; i <= 12; i++)
        {
            float t = i / 12f;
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
