using UnityEngine;

public class Fielder : MonoBehaviour
{
    public string RoleName;
    public float Speed = 5.8f;
    public Vector3 Home;
    public PlayerFigure Figure;
    public bool HasBall { get; private set; }
    public bool DidDive { get; private set; }
    public float GroundSpeed => speed;
    public bool Acting => Time.time < actionUntil;
    CricketBall heldBall;
    Transform hand;
    AthleteMotion motion;
    CricketPlayerAnimationController animation;
    float speed, actionUntil, releaseAt;
    string action;
    Vector3 throwTarget;

    void Cache()
    {
        if (animation == null) animation = GetComponentInChildren<CricketPlayerAnimationController>();
        if (motion == null) motion = GetComponentInChildren<AthleteMotion>();
        if (hand == null) hand = BallGrip.FindOrCreate(transform);
    }

    public void ResetHome(bool snap = true)
    {
        HasBall = DidDive = false; heldBall = null; action = null;
        speed = actionUntil = releaseAt = 0;
        if (snap) transform.position = new Vector3(Home.x, transform.position.y, Home.z);
        Cache();
        Face(PitchDimensions.BatterCrease);
        GroundMotion.Animate(transform, 0);
    }

    public bool WalkHome()
    {
        if (!GroundMotion.Step(transform, Home, ref speed, 2.15f))
        { GroundMotion.Animate(transform, speed); return false; }
        GroundMotion.Animate(transform, 0);
        Face(PitchDimensions.BatterCrease);
        return true;
    }

    public void Chase(Vector3 target)
    {
        if (Acting) return;
        GroundMotion.Step(transform, target, ref speed, Speed);
        GroundMotion.Animate(transform, speed);
        if (Figure != null) Figure.SetMoving(speed > .1f);
    }

    public void DiveToward(Vector3 target)
    {
        if (Acting) return;
        Cache();
        DidDive = true;
        action = "dive";
        actionUntil = Time.time + 1f;
        speed = 0;
        if (motion != null && motion.Ready) motion.PlayClip("Dive_Catch_Right");
        else if (animation != null) animation.Play("dive", 1f);
        Face(target);
    }

    void Face(Vector3 target)
    {
        Vector3 d = target - transform.position; d.y = 0;
        if (d.sqrMagnitude < .01f) return;
        Vector3 facing = animation != null && animation.HasRolePose ? animation.ModelForward : transform.forward;
        facing.y = 0;
        if (facing.sqrMagnitude > .001f) transform.rotation = Quaternion.FromToRotation(facing, d.normalized) * transform.rotation;
    }

    public bool TryCatch(CricketBall ball)
    {
        if (ball == null || ball.IsHeld || ball.HasBouncedAfterHit || HasBall) return false;
        Cache();
        if (hand == null) return false; // no invisible proximity catch
        float gap = FlatDistance(ball.transform.position);
        if (gap < 1.6f && ball.transform.position.y > .35f && ball.transform.position.y < 2.2f && !Acting)
        {
            Face(ball.transform.position); speed = 0;
            action = "catch";
            actionUntil = Time.time + 1.4f;
            string clip = ball.transform.position.y > 1.45f ? "Catch_Overhead" :
                ball.transform.position.y < .65f ? "Catch_Low" : "Catch_Chest_Height";
            if (motion != null && motion.Ready) motion.PlayClip(clip);
            else if (animation != null) animation.Play("catch", 1.2f);
        }
        // Only collect if the actual animated hand reaches the ball.
        if (action != "catch" && action != "dive") return false;
        if (Vector3.Distance(ball.transform.position, hand.position) > .23f) return false;
        Take(ball); return true;
    }

    public bool TryGather(CricketBall ball)
    {
        if (ball == null || ball.IsHeld || HasBall || !ball.HasBouncedAfterHit || ball.transform.position.y > .42f) return false;
        Cache();
        if (hand == null) return false;
        float distance = FlatDistance(ball.transform.position);
        if (distance < .88f && !Acting)
        {
            Face(ball.transform.position);
            speed = 0; action = "pickup"; actionUntil = Time.time + 1.75f;
            if (motion != null && motion.Ready) motion.PlayClip("Ground_Ball_Pickup");
            else if (animation != null) animation.Play("pickup", 1.2f);
        }
        if (action != "pickup" || Vector3.Distance(ball.transform.position, hand.position) > .26f) return false;
        Take(ball); return true;
    }

    void Take(CricketBall ball)
    {
        heldBall = ball; HasBall = true;
        ball.HoldAt(hand);
        actionUntil = Time.time + .45f;
    }

    public bool ThrowAt(Vector3 target)
    {
        if (!HasBall || heldBall == null) return false;
        Cache();
        if (releaseAt <= 0)
        {
            Face(target); speed = 0;
            throwTarget = target;
            action = "throw";
            bool authored = motion != null && motion.Ready && motion.PlayClip("Overarm_Throw");
            if (!authored && animation != null) animation.Play("throw", .84f);
            releaseAt = Time.time + (authored ? 25f / 30f : .62f);
            actionUntil = releaseAt + .6f;
            return false;
        }
        if (Time.time < releaseAt) return false;
        if (motion != null && motion.Ready) motion.Sample(25f/30f);
        Vector3 origin = hand != null ? hand.position : heldBall.transform.position;
        heldBall.transform.position = origin;
        Vector3 destination = throwTarget + Vector3.up * .40f;
        Vector3 delta = destination - origin;
        float duration = Mathf.Clamp(new Vector2(delta.x,delta.z).magnitude / 21f, .23f, 2.4f);
        Vector3 velocity = (delta - Physics.gravity * (.5f * duration * duration)) / duration;
        heldBall.ReleaseThrow(velocity);
        HasBall = false; heldBall = null; releaseAt = 0;
        return true;
    }

    public bool ReturnToward(Vector3 target)
    {
        if (!HasBall) return false;
        if (releaseAt > 0) return ThrowAt(target);
        if (Acting) return false;
        // Throw from fielding position, rather than skating up the pitch.
        return ThrowAt(target);
    }

    float FlatDistance(Vector3 p)
    {
        Vector3 delta = p - transform.position; delta.y = 0; return delta.magnitude;
    }
}
