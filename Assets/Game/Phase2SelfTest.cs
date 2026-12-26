using System;
using System.IO;
using UnityEngine;

[DefaultExecutionOrder(50)]
public class Phase2SelfTest : MonoBehaviour
{
    public BallPrototypeDirector Director;

    float startTime;
    bool moved;
    bool swung;
    bool finished;
    float fielderStartDistance;
    bool chaseSampled;

    public static bool ShouldRun()
    {
        foreach (string arg in Environment.GetCommandLineArgs())
        {
            if (string.Equals(arg, "-cricketPhase2Test", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    void Start()
    {
        startTime = Time.time;
        Debug.Log("PHASE2_SELFTEST_START");
        if (Director == null)
        {
            Fail("missing director");
            return;
        }

        Director.SetRole(PlayRole.Batting);
        if (Director.BatterControl != null)
        {
            float startX = Director.BatterControl.Batter.position.x;
            Director.BatterControl.Nudge(0.45f);
            moved = Mathf.Abs(Director.BatterControl.Batter.position.x - startX) > 0.2f;
        }

        if (Director.Bowler != null)
        {
            Director.Bowler.SetAim(0.92f, 0.8f);
        }

        float expectedX = Director.BatterControl != null ? Director.BatterControl.StanceX : 0f;
        Director.BowlNext();
        if (Director.BatterControl != null)
            moved &= Mathf.Abs(Director.BatterControl.Batter.position.x - expectedX) < 0.01f;
    }

    void Update()
    {
        if (finished || Director == null || Director.Ball == null)
        {
            return;
        }

        TryAutoSwing();

        if (!chaseSampled && Director.Ball.WasHit && Director.Fielders != null)
        {
            chaseSampled = true;
            fielderStartDistance = ClosestFielderDistance();
        }

        if (Director.Ball.WasHit && Time.time - startTime > 0.2f && chaseSampled && ClosestFielderDistance() < fielderStartDistance - 0.2f)
        {
            float now = ClosestFielderDistance();
            bool chased = true;
            bool cameras = Director.Cameras != null;
            bool line = Director.LastBowlLineX > 0.2f;
            if (moved && chased && cameras && line)
            {
                Pass($"moved chased cameras lineX={Director.LastBowlLineX:F2} fielder {fielderStartDistance:F2}->{now:F2}");
            }
            else
            {
                Fail($"moved={moved} chased={chased} cameras={cameras} line={line} lineX={Director.LastBowlLineX:F2} fielder {fielderStartDistance:F2}->{now:F2}");
            }

            return;
        }

        if (Time.time - startTime > 10f)
        {
            Fail($"timeout moved={moved} hit={Director.Ball.WasHit} bounce={Director.Ball.BounceCount} outcome={Director.LastOutcome}");
        }
    }

    void TryAutoSwing()
    {
        if (finished || swung || Director.Ball == null || Director.Bat == null || !Director.DeliveryLive)
        {
            return;
        }

        if (Director.Timing01 < 0.46f)
        {
            return;
        }

        swung = true;
        if (Director.BatterControl != null)
        {
            Director.BatterControl.SelectShot(ShotKind.Drive);
        }

        Director.Bat.TrySwing(1f, 0.28f);
    }

    float ClosestFielderDistance()
    {
        if (Director.Fielders == null || Director.Fielders.Fielders == null)
        {
            return 999f;
        }

        float best = 999f;
        Vector3 ball = Director.Ball.transform.position;
        for (int i = 0; i < Director.Fielders.Fielders.Length; i++)
        {
            Fielder fielder = Director.Fielders.Fielders[i];
            if (fielder == null)
            {
                continue;
            }

            best = Mathf.Min(best, Vector3.Distance(fielder.transform.position, ball));
        }

        return best;
    }

    void Pass(string detail)
    {
        finished = true;
        WriteResult("PASS " + detail);
        Debug.Log("PHASE2_SELFTEST_PASS " + detail);
        ExitEditor(0);
    }

    void Fail(string detail)
    {
        finished = true;
        WriteResult("FAIL " + detail);
        Debug.LogError("PHASE2_SELFTEST_FAIL " + detail);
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
