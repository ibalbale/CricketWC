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

    public bool Settled => settled;
    public bool LastDive { get; private set; }
    public string Status { get; private set; } = "";

    public void ResetField()
    {
        chaser = null;
        returning = false;
        settled = false;
        LastDive = false;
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

        if (chaser == null)
        {
            chaser = Closest();
            Status = chaser != null ? chaser.RoleName + " chasing" : "";
        }

        if (chaser == null)
        {
            return;
        }

        if (!returning)
        {
            float gap = Vector3.Distance(new Vector3(chaser.transform.position.x, 0f, chaser.transform.position.z), new Vector3(Ball.transform.position.x, 0f, Ball.transform.position.z));
            if (!LastDive && gap < 8.5f)
            {
                chaser.DiveToward(Ball.transform.position);
                LastDive = true;
                Status = chaser.RoleName + " diving";
            }

            chaser.Chase(Ball.transform.position);

            if (chaser.TryGather(Ball))
            {
                if (!Ball.HasBouncedAfterHit && Ball.transform.position.y > 0.45f)
                {
                    settled = true;
                    Status = "Caught by " + chaser.RoleName;
                    if (Director != null)
                    {
                        Director.NotifyFielded("Caught");
                    }

                    return;
                }

                returning = true;
                Status = chaser.RoleName + " returning the ball";
            }

            return;
        }

        Vector3 crease = PitchDimensions.BowlerStumps;
        if (chaser.ReturnToward(crease))
        {
            settled = true;
            Status = "Ball returned";
            if (Director != null)
            {
                Director.NotifyFielded("Returned");
            }
        }
    }

    Fielder Closest()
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

            float distance = Vector3.Distance(fielder.transform.position, ball);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = fielder;
            }
        }

        return best;
    }
}
