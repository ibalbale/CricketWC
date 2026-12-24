using UnityEngine;

public class Fielder : MonoBehaviour
{
    public string RoleName;
    public float Speed = 12.5f;
    public Vector3 Home;
    public PlayerFigure Figure;

    public bool HasBall { get; private set; }
    public bool DidDive { get; private set; }

    CricketBall heldBall;
    float diveUntil;

    public void ResetHome()
    {
        HasBall = false;
        heldBall = null;
        DidDive = false;
        diveUntil = 0f;
        transform.position = Home;
        transform.rotation = Quaternion.identity;
    }

    public void DiveToward(Vector3 target)
    {
        DidDive = true;
        diveUntil = Time.time + 0.55f;
        if (Figure != null)
        {
            Figure.BeginDive(target);
        }

        Vector3 flat = new Vector3(target.x, transform.position.y, target.z);
        transform.position = Vector3.MoveTowards(transform.position, flat, Speed * 1.8f * Step());
    }

    public void Chase(Vector3 target)
    {
        Vector3 flat = new Vector3(target.x, transform.position.y, target.z);
        float speed = Time.time < diveUntil ? Speed * 1.8f : Speed;
        transform.position = Vector3.MoveTowards(transform.position, flat, speed * Step());
        if (Figure != null)
        {
            Figure.SetMoving(true);
        }
        Vector3 look = flat - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look), 8f * Time.deltaTime);
        }
    }

    public bool TryGather(CricketBall ball)
    {
        if (ball == null || ball.IsHeld)
        {
            return false;
        }

        float distance = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(ball.transform.position.x, 0f, ball.transform.position.z));
        float reach = Time.time < diveUntil ? 1.55f : 0.85f;
        if (distance > reach)
        {
            return false;
        }

        if (ball.transform.position.y > 1.7f)
        {
            return false;
        }

        heldBall = ball;
        HasBall = true;
        ball.Hold(transform);
        return true;
    }

    public bool ReturnToward(Vector3 target)
    {
        if (!HasBall)
        {
            return false;
        }

        Chase(target);
        float distance = Vector3.Distance(new Vector3(transform.position.x, 0f, transform.position.z), new Vector3(target.x, 0f, target.z));
        if (distance > 1.3f)
        {
            return false;
        }

        if (heldBall != null)
        {
            Vector3 throwVelocity = (target + Vector3.up * 0.4f - heldBall.transform.position).normalized * 14f;
            throwVelocity.y = 2.2f;
            heldBall.ReleaseThrow(throwVelocity);
        }

        HasBall = false;
        heldBall = null;
        return true;
    }

    static float Step()
    {
        return Time.deltaTime > 0.0001f ? Time.deltaTime : 0.02f;
    }
}
