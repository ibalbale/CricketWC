using System.Collections;
using UnityEngine;

// The one-over slice has a single ball, attached to a bone socket until delivery.
// The match director starts flight only when this sequence reaches release.
public sealed class DeliverySequence : MonoBehaviour
{
    public BallPrototypeDirector Director;
    public bool Preparing { get; private set; }
    public bool Returning { get; private set; }
    public Vector3 Mark { get; private set; }
    Vector3 crease;
    Transform bowler, hand;
    AthleteMotion motion;
    CricketPlayerAnimationController legacy;
    Coroutine task;
    float speed;
    bool initialized;

    public void Initialize()
    {
        if (initialized || Director == null || Director.BowlerActor == null) return;
        bowler = Director.BowlerActor;
        crease = bowler.position;
        Mark = crease - Vector3.forward * 5.8f;
        motion = bowler.GetComponentInChildren<AthleteMotion>();
        legacy = bowler.GetComponentInChildren<CricketPlayerAnimationController>();
        hand = BallGrip.FindOrCreate(bowler);
        initialized = true;
        bowler.position = Mark;
        ReadyBall();
    }

    public void ReadyBall()
    {
        if (Director == null || Director.Ball == null) return;
        if (hand != null) Director.Ball.HoldAt(hand);
        else Director.Ball.HideDeadBall(); // never leave a fake hovering ball
        if (motion != null && motion.Ready) motion.PlayClip("Bowler_Idle_Ball", true);
        else if (legacy != null) legacy.Play("idle");
    }

    public bool Begin(DeliveryKind kind, Vector3 bounce, float pace, Vector3 spin)
    {
        Initialize();
        if (!initialized || Preparing || Returning) return false;
        task = StartCoroutine(Approach(kind, bounce, pace, spin));
        return true;
    }

    IEnumerator Approach(DeliveryKind kind, Vector3 bounce, float pace, Vector3 spin)
    {
        Preparing = true;
        speed = 0;
        while (!GroundMotion.Step(bowler, crease, ref speed, 3.2f))
        {
            GroundMotion.Animate(bowler, speed, true);
            yield return null;
        }
        var ready = motion != null && motion.Ready && motion.PlayClip(AthleteMotion.DeliveryClip(kind));
        float release = ready ? AthleteMotion.ReleaseTime(kind) : .65f;
        if (!ready && legacy != null) legacy.Play("bowl-release", release);
        float elapsed = 0;
        while (elapsed < release)
        {
            elapsed += Time.deltaTime;
            yield return null;
        }
        // Exact authored release sample; ball center read from the hand socket.
        if (ready) motion.Sample(release);
        else if (legacy != null) legacy.EvaluatePose();
        Vector3 from = hand != null ? hand.position : PitchDimensions.BowlerRelease;
        Preparing = false;
        task = null;
        Director.ReleaseDelivery(kind, from, bounce, pace, spin);
        if (!ready && legacy != null) legacy.Play("bowl-follow-through", .75f);
    }

    public void BeginReturn()
    {
        Initialize();
        if (!initialized || Returning) return;
        if (task != null) StopCoroutine(task);
        Preparing = false;
        task = StartCoroutine(ReturnToMark());
    }

    IEnumerator ReturnToMark()
    {
        Returning = true;
        // Dead ball is hidden until the between-delivery return is complete.
        Director.Ball.HideDeadBall();
        speed = 0;
        while (!GroundMotion.Step(bowler, Mark, ref speed, 1.9f))
        {
            GroundMotion.Animate(bowler, speed);
            yield return null;
        }
        Vector3 facing = legacy != null && legacy.HasRolePose ? legacy.ModelForward : bowler.forward;
        facing = Vector3.ProjectOnPlane(facing, Vector3.up);
        if (facing.sqrMagnitude > .001f)
            bowler.rotation = Quaternion.FromToRotation(facing, Vector3.forward) * bowler.rotation;
        ReadyBall();
        Returning = false;
        task = null;
    }

    public void CancelAndReset()
    {
        if (task != null) StopCoroutine(task);
        task = null;
        Preparing = Returning = false;
        if (initialized) { bowler.position = Mark; ReadyBall(); }
    }
}
