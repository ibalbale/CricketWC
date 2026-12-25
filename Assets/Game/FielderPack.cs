using UnityEngine;

public class FielderPack : MonoBehaviour
{
    public Fielder[] Fielders;
    public CricketBall Ball;
    public BallPrototypeDirector Director;
    public bool ChaseEnabled = true;

    Fielder chaser;
    bool returning;
    bool settled;
    bool thrown;

    public bool Settled => settled;
    public bool LastDive { get; private set; }
    public bool LastCatch { get; private set; }
    public string Status { get; private set; } = "";

    public void ResetField()
    {
        chaser = null;
        returning = false;
        settled = false;
        thrown = false;
        LastDive = false;
        LastCatch = false;
        Status = "";
        if (Fielders == null)
        {
            return;
        }

        for (int i = 0; i < Fielders.Length; i++)
        {
            if (Fielders[i] != null)
            {
                Fielders[i].ResetHome();
            }
        }
    }

    void Update()
    {
        if (!ChaseEnabled || Ball == null || Fielders == null || Fielders.Length == 0)
        {
            return;
        }

        if (Director != null && !Director.BallInPlay)
        {
            return;
        }

        if (!Ball.WasHit && !Ball.IsHeld)
        {
            return;
        }

        if (settled)
        {
            return;
        }

        if (thrown)
        {
            WatchThrow();
            return;
        }

        if (!returning)
        {
            if (TryAnyCatch())
            {
                return;
            }

            chaser = BestChaser();
            if (chaser == null)
            {
                return;
            }

            Vector3 intercept = InterceptPoint();
            float gap = FlatDistance(chaser.transform.position, Ball.transform.position);
            bool ballLow = Ball.transform.position.y < 0.85f;
            if (!LastDive && gap < 2.1f && ballLow)
            {
                chaser.DiveToward(Ball.transform.position);
                LastDive = true;
                Status = chaser.RoleName + " diving";
            }
            else
            {
                chaser.Chase(intercept);
                Status = chaser.RoleName + " chasing";
            }

            if (chaser.TryCatch(Ball) || TryAnyCatch())
            {
                return;
            }

            Fielder gatherer = ClosestToBall();
            if (gatherer != null && gatherer.TryGather(Ball))
            {
                chaser = gatherer;
                returning = true;
                Status = chaser.RoleName + " throwing at the stumps";
            }

            return;
        }

        Vector3 target = Director != null ? Director.RunOutTarget : PitchDimensions.BowlerStumps;
        chaser.Chase(target);
        if (chaser.ReturnToward(target))
        {
            thrown = true;
            Status = chaser.RoleName + " threw at the stumps";
        }
    }

    bool TryAnyCatch()
    {
        if (Ball.HasBouncedAfterHit)
        {
            return false;
        }

        for (int i = 0; i < Fielders.Length; i++)
        {
            Fielder fielder = Fielders[i];
            if (fielder == null || !fielder.TryCatch(Ball))
            {
                continue;
            }

            chaser = fielder;
            settled = true;
            LastCatch = true;
            Status = "Caught by " + fielder.RoleName;
            if (Director != null)
            {
                Director.NotifyFielded("Caught");
            }

            return true;
        }

        return false;
    }

    void WatchThrow()
    {
        if (Director == null)
        {
            return;
        }

        if (Director.LastOutcome == "Run out" || Director.LastOutcome == "Bowled")
        {
            settled = true;
            return;
        }

        Vector3 target = Director.RunOutTarget;
        float distance = Vector3.Distance(new Vector3(Ball.transform.position.x, 0f, Ball.transform.position.z), new Vector3(target.x, 0f, target.z));
        if (Ball.HasBounced || distance < 0.7f || Ball.transform.position.y < 0.08f)
        {
            if (!Director.BatterSafe)
            {
                Status = "Runners still going";
                return;
            }

            settled = true;
            Status = "Batter home";
            Director.NotifyFielded("Returned");
        }
    }

    Vector3 InterceptPoint()
    {
        Vector3 ball = Ball.transform.position;
        if (Ball.Body == null || Ball.HasBouncedAfterHit)
        {
            return ball;
        }

        Vector3 velocity = Ball.Body.linearVelocity;
        float height = Mathf.Max(0.05f, ball.y - PitchDimensions.BallRadius);
        float gravity = Mathf.Abs(Physics.gravity.y);
        float discriminant = velocity.y * velocity.y + 2f * gravity * height;
        float time = discriminant > 0f ? (velocity.y + Mathf.Sqrt(discriminant)) / gravity : 0.35f;
        time = Mathf.Clamp(time, 0.05f, 1.6f);
        return ball + new Vector3(velocity.x, 0f, velocity.z) * time;
    }

    Fielder BestChaser()
    {
        Vector3 target = InterceptPoint();
        Fielder best = null;
        float bestDistance = float.MaxValue;
        for (int i = 0; i < Fielders.Length; i++)
        {
            Fielder fielder = Fielders[i];
            if (fielder == null)
            {
                continue;
            }

            float distance = FlatDistance(fielder.transform.position, target);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = fielder;
            }
        }

        return best;
    }

    Fielder ClosestToBall()
    {
        Fielder best = null;
        float bestDistance = float.MaxValue;
        Vector3 ball = Ball.transform.position;
        for (int i = 0; i < Fielders.Length; i++)
        {
            Fielder fielder = Fielders[i];
            if (fielder == null)
            {
                continue;
            }

            float distance = FlatDistance(fielder.transform.position, ball);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = fielder;
            }
        }

        return best;
    }

    static float FlatDistance(Vector3 a, Vector3 b)
    {
        return Vector3.Distance(new Vector3(a.x, 0f, a.z), new Vector3(b.x, 0f, b.z));
    }
}
