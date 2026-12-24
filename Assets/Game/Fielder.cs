using UnityEngine;

public class Fielder : MonoBehaviour
{
    public string RoleName;
    public float Speed = 7.2f;
    public Vector3 Home;

    public bool HasBall { get; private set; }

    CricketBall heldBall;

    public void ResetHome()
    {
        HasBall = false;
        heldBall = null;
        transform.position = Home;
    }

    public void Chase(Vector3 target)
    {
        Vector3 flat = new Vector3(target.x, transform.position.y, target.z);
        transform.position = Vector3.MoveTowards(transform.position, flat, Speed * Time.deltaTime);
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
        if (distance > 0.85f)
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
}
