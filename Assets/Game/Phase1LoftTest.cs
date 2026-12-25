using System;
using System.IO;
using System.Text;
using UnityEngine;

[DefaultExecutionOrder(50)]
public class Phase1LoftTest : MonoBehaviour
{
    public BallPrototypeDirector Director;

    float startTime;
    float hitTime;
    float landTime;
    float maxHeight;
    int bounceAtHit;
    int frames;
    int framesOutOfView;
    bool swung;
    bool hit;
    bool landed;
    bool finished;
    Vector3 hitPosition;
    Vector3 launchVelocity;
    Vector3 landPosition;
    Vector3 maxHeightPosition;

    public static bool ShouldRun()
    {
        foreach (string arg in Environment.GetCommandLineArgs())
        {
            if (string.Equals(arg, "-cricketLoftTest", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    void Start()
    {
        startTime = Time.time;
        Debug.Log("PHASE1_LOFT_START");
        if (Director != null)
        {
            if (Director.ShotDirection != null)
                Director.ShotDirection.SetDirection(ShotDirection.StraightDrive, ShotIntent.Lofted, false);
            Director.BowlNext();
        }
    }

    void FixedUpdate()
    {
        TryAutoSwing();
    }

    void LateUpdate()
    {
        if (finished || Director == null || Director.Ball == null)
        {
            return;
        }

        TryAutoSwing();
        CricketBall ball = Director.Ball;

        if (!hit && ball.WasHit)
        {
            hit = true;
            hitTime = Time.time;
            hitPosition = ball.transform.position;
            launchVelocity = ball.Body.linearVelocity;
            bounceAtHit = ball.BounceCount;
            maxHeight = hitPosition.y;
            maxHeightPosition = hitPosition;
            Debug.Log($"PHASE1_LOFT_HIT pos={hitPosition} vel={launchVelocity}");
        }

        if (hit)
        {
            Vector3 position = ball.transform.position;
            if (position.y > maxHeight)
            {
                maxHeight = position.y;
                maxHeightPosition = position;
            }

            SampleCamera(position);

            // A legal airborne boundary ends the delivery and freezes the ball.
            // The distance to the rope is a lower bound on the lofted carry.
            if (!landed && ((ball.BounceCount > bounceAtHit && position.y < 0.35f) || Director.LastOutcome == "SIX"))
            {
                landed = true;
                landTime = Time.time;
                landPosition = position;
                Finish();
                return;
            }
        }

        if (Time.time - startTime > 10f)
        {
            Fail("timeout");
        }
    }

    void TryAutoSwing()
    {
        if (finished || swung || Director == null || Director.Ball == null || Director.Bat == null)
        {
            return;
        }

        if (!Director.DeliveryLive)
        {
            return;
        }

        if (Director.Timing01 < 0.46f)
        {
            return;
        }

        swung = true;
        Director.Bat.TrySwing(1f, 0.28f);
    }

    void SampleCamera(Vector3 ballPosition)
    {
        Camera camera = Camera.main;
        frames++;
        if (camera == null)
        {
            framesOutOfView++;
            return;
        }

        Vector3 viewport = camera.WorldToViewportPoint(ballPosition);
        bool inView = viewport.z > 0.2f && viewport.x > 0.02f && viewport.x < 0.98f && viewport.y > 0.02f && viewport.y < 0.98f;
        if (!inView)
        {
            framesOutOfView++;
        }
    }

    void Finish()
    {
        float hang = landTime - hitTime;
        float carry = Vector3.Distance(new Vector3(hitPosition.x, 0f, hitPosition.z), new Vector3(landPosition.x, 0f, landPosition.z));
        float outRatio = frames == 0 ? 1f : (float)framesOutOfView / frames;
        bool lofted = maxHeight >= 2f && launchVelocity.y >= 4f;
        bool hung = hang >= 0.45f;
        bool carried = carry >= 8f;
        bool cameraOk = outRatio <= 0.2f;

        StringBuilder report = new StringBuilder();
        report.AppendLine($"launchVel={launchVelocity}");
        report.AppendLine($"hitPos={hitPosition}");
        report.AppendLine($"maxHeight={maxHeight:F2} at {maxHeightPosition}");
        report.AppendLine($"hangSeconds={hang:F2}");
        report.AppendLine($"landPos={landPosition}");
        report.AppendLine($"carryMeters={carry:F2}");
        report.AppendLine($"cameraOutRatio={outRatio:F2} framesOut={framesOutOfView}/{frames}");
        report.AppendLine($"lofted={lofted} hung={hung} carried={carried} cameraOk={cameraOk}");

        bool pass = lofted && hung && carried && cameraOk;
        WriteResult((pass ? "PASS" : "FAIL") + "\n" + report);
        Debug.Log((pass ? "PHASE1_LOFT_PASS\n" : "PHASE1_LOFT_FAIL\n") + report);
        finished = true;
        ExitEditor(pass ? 0 : 1);
    }

    void Fail(string detail)
    {
        finished = true;
        string report = $"FAIL {detail} hit={hit} landed={landed} maxHeight={maxHeight:F2} outcome={Director.LastOutcome}";
        WriteResult(report);
        Debug.LogError("PHASE1_LOFT_FAIL " + report);
        ExitEditor(1);
    }

    static void ExitEditor(int code)
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(code);
#else
        Application.Quit(code);
#endif
    }

    static void WriteResult(string text)
    {
        string path = Path.Combine(Application.dataPath, "..", "Logs", "phase1-selftest.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, text);
    }
}
