using UnityEngine;

public class BatterRun : MonoBehaviour
{
    public Transform Batter;
    public Transform NonStriker;
    public float Speed = 6.4f;

    public bool Running { get; private set; }
    public bool BatterSafe { get; private set; } = true;
    public Vector3 TargetStumps { get; private set; }

    Vector3 batterHome;
    Vector3 nonStrikerHome;
    Vector3 batterGoal;
    Vector3 nonStrikerGoal;

    public void CaptureHomes()
    {
        if (Batter != null)
        {
            batterHome = Batter.position;
        }

        if (NonStriker != null)
        {
            nonStrikerHome = NonStriker.position;
        }

        BatterSafe = true;
        Running = false;
        TargetStumps = PitchDimensions.BowlerStumps;
    }

    public void StartRun()
    {
        if (Batter == null)
        {
            return;
        }

        Running = true;
        BatterSafe = false;
        batterGoal = new Vector3(PitchDimensions.BowlerStumps.x - 0.7f, Batter.position.y, PitchDimensions.BowlerStumps.z + 1.1f);
        TargetStumps = PitchDimensions.BowlerStumps;
        PlayRun(Batter);
        if (NonStriker != null)
        {
            nonStrikerGoal = new Vector3(PitchDimensions.BatterStumps.x + 0.8f, NonStriker.position.y, PitchDimensions.BatterCrease.z);
            PlayRun(NonStriker);
        }
    }

    public void StopRun()
    {
        Running = false;
        BatterSafe = true;
        if (Batter != null)
        {
            Batter.position = batterHome;
        }

        if (NonStriker != null)
        {
            NonStriker.position = nonStrikerHome;
        }
    }

    public void CancelRun()
    {
        Running = false;
        BatterSafe = true;
    }

    void Update()
    {
        if (!Running || Batter == null)
        {
            return;
        }

        Batter.position = Vector3.MoveTowards(Batter.position, batterGoal, Speed * Time.deltaTime);
        bool nonStrikerHomeSafe = true;
        if (NonStriker != null)
        {
            NonStriker.position = Vector3.MoveTowards(NonStriker.position, nonStrikerGoal, Speed * Time.deltaTime);
            nonStrikerHomeSafe = FlatGap(NonStriker.position, nonStrikerGoal) < 0.35f;
        }

        if (FlatGap(Batter.position, batterGoal) < 0.35f && nonStrikerHomeSafe)
        {
            BatterSafe = true;
            Running = false;
            TargetStumps = PitchDimensions.BatterStumps;
        }
    }

    static void PlayRun(Transform actor)
    {
        if (actor == null)
        {
            return;
        }

        CricketPlayerAnimationController animation = actor.GetComponent<CricketPlayerAnimationController>();
        if (animation == null)
        {
            animation = actor.GetComponentInChildren<CricketPlayerAnimationController>();
        }

        if (animation != null)
        {
            animation.Play("run", 4f);
        }
    }

    static float FlatGap(Vector3 from, Vector3 to)
    {
        return Vector3.Distance(new Vector3(from.x, 0f, from.z), new Vector3(to.x, 0f, to.z));
    }
}
