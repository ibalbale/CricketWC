using UnityEngine;

public class Fielder : MonoBehaviour
{
    public string RoleName;
    public float Speed = 8.6f;
    public Vector3 Home;
    public PlayerFigure Figure;

    public bool HasBall { get; private set; }
    public bool DidDive { get; private set; }

    CricketBall heldBall;
    CricketPlayerAnimationController animation;
    float diveUntil;

    public void ResetHome()
    {
        HasBall = false;
        heldBall = null;
        DidDive = false;
        diveUntil = 0f;
        transform.position = Ground(Home);
        transform.rotation = Quaternion.identity;
        PlayMotion("idle", 0.2f);
    }

    public void DiveToward(Vector3 target)
    {
        DidDive = true;
        PlayMotion("dive", 0.5f);
        diveUntil = Time.time + 0.5f;
        if (Figure != null)
        {
            Figure.BeginDive(target);
        }

        Vector3 flat = Ground(target);
        transform.position = Vector3.MoveTowards(Ground(transform.position), flat, Speed * 1.35f * Step());
    }

    public void Chase(Vector3 target)
    {
        Vector3 flat = Ground(target);
        float speed = Time.time < diveUntil ? Speed * 1.25f : Speed;
        transform.position = Vector3.MoveTowards(Ground(transform.position), flat, speed * Step());
        if (Figure != null) Figure.SetMoving(true);
        if (Time.time >= diveUntil) PlayMotion("run", 0.3f);

        Vector3 look = flat - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 8f * Time.deltaTime);
        }
    }

    public bool TryCatch(CricketBall ball)
    {
        if (ball == null || ball.IsHeld || ball.HasBouncedAfterHit)
        {
            return false;
        }

        float distance = FlatDistance(ball.transform.position);
        float reach = Time.time < diveUntil ? 1.45f : 1.15f;
        if (distance > reach)
        {
            return false;
        }

        if (ball.transform.position.y < 0.35f || ball.transform.position.y > 2.8f)
        {
            return false;
        }

        heldBall = ball;
        HasBall = true;
        ball.Hold(transform);
        PlayMotion("catch", 0.65f);
        return true;
    }

    public bool TryGather(CricketBall ball)
    {
        if (ball == null || ball.IsHeld)
        {
            return false;
        }

        if (FlatDistance(ball.transform.position) > (Time.time < diveUntil ? 1.45f : 1.15f))
        {
            return false;
        }

        if (ball.transform.position.y > 1.55f)
        {
            return false;
        }

        heldBall = ball;
        HasBall = true;
        ball.Hold(transform);
        PlayMotion("pickup", 0.45f);
        return true;
    }

    public bool ThrowAt(Vector3 target)
    {
        if (!HasBall || heldBall == null)
        {
            return false;
        }

        Vector3 from = heldBall.transform.position;
        Vector3 to = target + Vector3.up * 0.35f;
        Vector3 throwVelocity = (to - from).normalized * 18f;
        throwVelocity.y = 1.6f;
        PlayMotion("throw", 0.5f);
        heldBall.ReleaseThrow(throwVelocity);
        HasBall = false;
        heldBall = null;
        return true;
    }

    public bool ReturnToward(Vector3 target)
    {
        if (!HasBall)
        {
            return false;
        }

        Chase(target);
        if (FlatDistance(target) > 8.5f)
        {
            return false;
        }

        return ThrowAt(target);
    }

    void PlayMotion(string state, float duration)
    {
        if (animation == null) animation = GetComponentInChildren<CricketPlayerAnimationController>();
        if (animation != null && animation.State != state) animation.Play(state, duration);
    }

    float FlatDistance(Vector3 target)
    {
        return Vector3.Distance(Ground(transform.position), Ground(target));
    }

    static Vector3 Ground(Vector3 value)
    {
        return new Vector3(value.x, 0f, value.z);
    }

    static float Step()
    {
        return Time.deltaTime > 0.0001f ? Time.deltaTime : 0.02f;
    }
}
