using UnityEngine;

public class BatterRun : MonoBehaviour
{
    public Transform Batter;
    public Transform NonStriker;
    public float Speed = 6.4f;

    public bool Running { get; private set; }
    public int CompletedRuns { get; private set; }
    public bool BatterSafe { get; private set; } = true;
    public Vector3 TargetStumps { get; private set; }

    Vector3 batterHome;
    Vector3 nonStrikerHome;
    Vector3 batterGoal;
    Vector3 nonStrikerGoal;
    Quaternion batterHomeRotation;
    Quaternion nonStrikerHomeRotation;

    public void CaptureHomes()
    {
        if (Batter != null)
        {
            batterHome = Batter.position;
            batterHomeRotation = Batter.rotation;
        }

        if (NonStriker != null)
        {
            nonStrikerHome = NonStriker.position;
            nonStrikerHomeRotation = NonStriker.rotation;
        }

        BatterSafe = true;
        CompletedRuns = 0;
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

    public void StopRun() => RestoreHomes(true);

    public void RestoreHomes(bool playStance)
    {
        Running = false;
        BatterSafe = true;
        if (Batter != null)
        {
            Batter.position = batterHome;
            Batter.rotation = batterHomeRotation;
            if (playStance) PlayStance(Batter);
        }

        if (NonStriker != null)
        {
            NonStriker.position = nonStrikerHome;
            NonStriker.rotation = nonStrikerHomeRotation;
            if (playStance) PlayStance(NonStriker);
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

        FaceRun(Batter, batterGoal, true);
        Batter.position = Vector3.MoveTowards(Batter.position, batterGoal, Speed * Time.deltaTime);
        bool nonStrikerHomeSafe = true;
        if (NonStriker != null)
        {
            FaceRun(NonStriker, nonStrikerGoal, false);
            NonStriker.position = Vector3.MoveTowards(NonStriker.position, nonStrikerGoal, Speed * Time.deltaTime);
            nonStrikerHomeSafe = FlatGap(NonStriker.position, nonStrikerGoal) < 0.35f;
        }

        if (FlatGap(Batter.position, batterGoal) < 0.35f && nonStrikerHomeSafe)
        {
            BatterSafe = true;
            CompletedRuns++;
            Running = false;
            PlayStance(Batter);
            PlayStance(NonStriker);
            TargetStumps = PitchDimensions.BatterStumps;
        }
    }

    static void FaceRun(Transform actor, Vector3 goal, bool modelIsReversed)
    {
        Vector3 direction = goal - actor.position;
        direction.y = 0f;
        if (direction.sqrMagnitude < 0.01f) return;
        Quaternion facing = Quaternion.LookRotation(modelIsReversed ? -direction : direction);
        if (!modelIsReversed)
        {
            var nonStrikerPose = actor.GetComponentInChildren<CricketPlayerAnimationController>();
            if (nonStrikerPose != null && nonStrikerPose.NonStriker && nonStrikerPose.HasRolePose)
                facing = Quaternion.FromToRotation(nonStrikerPose.ModelForward, direction.normalized) * actor.rotation;
        }
        actor.rotation = Quaternion.Slerp(actor.rotation, facing, 12f * Time.deltaTime);
    }

    static void PlayStance(Transform actor)
    {
        if (actor == null) return;
        var animation = actor.GetComponentInChildren<CricketPlayerAnimationController>();
        if (animation != null) animation.Play("stance", 0.2f);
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
