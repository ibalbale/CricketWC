using UnityEngine;

public class FielderPack : MonoBehaviour
{
    public Fielder[] Fielders;
    public CricketBall Ball;
    public BallPrototypeDirector Director;
    public bool ChaseEnabled = true;
    Fielder chaser, backup;
    bool returning, settled, thrown;
    float thrownAt, assignmentTime;
    Vector3 throwTarget;
    public Fielder ActiveChaser => chaser;
    public bool Recovering { get; private set; }
    public bool Settled => settled;
    public bool LastDive { get; private set; }
    public bool LastCatch { get; private set; }
    public string Status { get; private set; } = "";

    public void ResetField(bool snap = true)
    {
        chaser = backup = null;
        returning = settled = thrown = Recovering = false;
        LastDive = LastCatch = false;
        Status = "";
        if (Fielders == null) return;
        foreach (Fielder f in Fielders) if (f != null) f.ResetHome(snap);
    }

    public void BeginRecovery()
    {
        ResetField(false);
        Recovering = true;
    }

    void Update()
    {
        if (Fielders == null || Fielders.Length == 0) return;
        if (Recovering)
        {
            bool allHome = true;
            foreach (Fielder f in Fielders) if (f != null && !f.WalkHome()) allHome = false;
            Recovering = !allHome;
            return;
        }
        if (!ChaseEnabled || Ball == null || Director == null || !Director.BallInPlay || settled) return;
        if (thrown) { WatchThrow(); return; }
        if (returning)
        {
            if (chaser != null && chaser.ReturnToward(Director.RunOutTarget))
            {
                thrown = true; thrownAt = Time.time; throwTarget = Director.RunOutTarget;
                Status = chaser.RoleName + " returned the ball";
            }
            return;
        }

        // Keep a designated chaser long enough to turn and accelerate.
        if (chaser == null || (Time.time > assignmentTime + 1.25f && !chaser.Acting))
        {
            Fielder candidate = BestChaser();
            if (candidate != null && (chaser == null || EstimateTravel(candidate) + .6f < EstimateTravel(chaser)))
            {
                chaser = candidate; backup = null;
                float nearest = float.MaxValue;
                foreach (Fielder f in Fielders) if (f != null && f != chaser)
                {
                    float d = EstimateTravel(f);
                    if (d < nearest) { nearest = d; backup = f; }
                }
            }
            assignmentTime = Time.time;
        }
        if (chaser == null) return;
        Vector3 target = Intercept(chaser);
        float gap = FlatDistance(chaser.transform.position, Ball.transform.position);
        // A low ball is gathered from a short distance ahead of the body.
        if (Ball.HasBouncedAfterHit && gap < 1.25f)
        {
            Vector3 towards = Ball.transform.position - chaser.transform.position;
            towards.y = 0;
            if (towards.sqrMagnitude > .001f) target = Ball.transform.position - towards.normalized * .48f;
        }
        if (!chaser.TryCatch(Ball))
        {
            if (chaser.TryGather(Ball))
            {
                returning = true; Status = chaser.RoleName + " preparing return"; return;
            }
            // Dive only when chasing a difficult low-ball opportunity.
            if (!LastDive && !chaser.Acting && gap < 1.15f && Ball.transform.position.y < .4f &&
                !Ball.HasBouncedAfterHit)
            { chaser.DiveToward(Ball.transform.position); LastDive = true; }
            else chaser.Chase(target);
        }
        else
        {
            settled = true; LastCatch = true; Status = "Caught by " + chaser.RoleName;
            Director.NotifyFielded("Caught"); return;
        }
        if (backup != null)
        {
            Vector3 away = backup.Home - target; away.y = 0;
            Vector3 support = target + (away.sqrMagnitude > .01f ? away.normalized : Vector3.right)*3.4f;
            backup.Chase(support);
        }
        Status = chaser.RoleName + (chaser.Acting ? " reaching" : " intercepting");
    }

    void WatchThrow()
    {
        if (!Director.BallInPlay) return;
        // The original delivery's bounce no longer determines return completion.
        // Allow the return to reach the target or physically stop first.
        float distance = FlatDistance(Ball.transform.position, throwTarget);
        bool delivered = distance < .85f && Ball.transform.position.y < 1.8f;
        bool stopped = Time.time - thrownAt > .7f && Ball.Body != null && Ball.Body.linearVelocity.magnitude < .7f;
        if ((delivered || stopped || Time.time - thrownAt > 3.5f) && Director.BatterSafe)
        {
            settled = true; Status = "Ball returned"; Director.NotifyFielded("Returned");
        }
    }

    Vector3 Predict(float t)
    {
        Vector3 p = Ball.transform.position;
        if (Ball.Body == null) return p;
        Vector3 v = Ball.Body.linearVelocity;
        Vector3 horizontal = Vector3.ProjectOnPlane(v, Vector3.up);
        if (Ball.HasBouncedAfterHit && p.y <= .20f)
        {
            float travelTime = Mathf.Min(t, horizontal.magnitude / 2.2f);
            return p + (horizontal.sqrMagnitude > .001f ? horizontal.normalized * Mathf.Max(0, horizontal.magnitude*travelTime - 1.1f*travelTime*travelTime) : Vector3.zero);
        }
        Vector3 predicted = p + v*t + Physics.gravity*(.5f*t*t);
        predicted.y = Mathf.Max(PitchDimensions.BallRadius, predicted.y);
        return predicted;
    }

    Vector3 Intercept(Fielder f)
    {
        // Search a future reachable location instead of chasing this frame's ball.
        for (float t=.15f; t<=3f; t+=.15f)
        {
            Vector3 p = Predict(t);
            if (p.y < 2.15f && FlatDistance(f.transform.position,p) <= f.Speed*t*.83f+.50f) return p;
        }
        return Predict(2.0f);
    }
    float EstimateTravel(Fielder f) => FlatDistance(f.transform.position, Intercept(f))/Mathf.Max(.1f,f.Speed);
    Fielder BestChaser()
    {
        Fielder best = null; float min = float.MaxValue;
        foreach (Fielder f in Fielders) if (f != null)
        {
            float eta=EstimateTravel(f);
            if (eta < min) { min=eta; best=f; }
        }
        return best;
    }
    static float FlatDistance(Vector3 a, Vector3 b)
    { Vector3 d=a-b;d.y=0;return d.magnitude; }
}
