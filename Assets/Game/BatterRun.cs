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
        if (NonStriker != null)
        {
            nonStrikerGoal = new Vector3(PitchDimensions.BatterStumps.x + 0.8f, NonStriker.position.y, PitchDimensions.BatterCrease.z);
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

    void Update()
    {
        if (!Running || Batter == null)
        {
            return;
        }

        Batter.position = Vector3.MoveTowards(Batter.position, batterGoal, Speed * Time.deltaTime);
        if (NonStriker != null)
        {
            NonStriker.position = Vector3.MoveTowards(NonStriker.position, nonStrikerGoal, Speed * Time.deltaTime);
        }

        float batterGap = Vector3.Distance(new Vector3(Batter.position.x, 0f, Batter.position.z), new Vector3(batterGoal.x, 0f, batterGoal.z));
        if (batterGap < 0.35f)
        {
            BatterSafe = true;
            Running = false;
            TargetStumps = PitchDimensions.BatterStumps;
        }
    }
}
