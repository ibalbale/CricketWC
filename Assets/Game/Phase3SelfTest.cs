using System;
using System.IO;
using UnityEngine;

[DefaultExecutionOrder(60)]
public class Phase3SelfTest : MonoBehaviour
{
    public BallPrototypeDirector Director;

    float startTime;
    bool finished;
    bool dove;
    bool swung;

    public static bool ShouldRun()
    {
        foreach (string arg in Environment.GetCommandLineArgs())
        {
            if (string.Equals(arg, "-cricketPhase3Test", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    void Start()
    {
        startTime = Time.time;
        Debug.Log("PHASE3_SELFTEST_START");
        if (Director != null)
        {
            Director.BowlNext();
        }
    }

    void Update()
    {
        if (finished)
        {
            return;
        }

        if (!swung && Director != null && Director.Ball != null && Director.DeliveryLive && Director.Bat != null && Director.Timing01 >= 0.46f)
        {
            swung = true;
            Director.Bat.TrySwing(1f, 0.28f, ShotKind.Drive);
        }

        if (Director != null && Director.Fielders != null && (Director.Fielders.LastDive || Director.Fielders.LastCatch))
        {
            dove = true;
        }

        bool stadium = (GameObject.Find("StrikePark") != null || GameObject.Find("Pavilion") != null) && GameObject.Find("BoundaryRope") != null;
        bool crowd = GameObject.Find("Crowd") != null;
        bool figure = GameObject.Find("Figure") != null || GameObject.Find("BatterModel") != null;
        if (stadium && crowd && figure && dove && Director != null && Director.Ball != null && Director.Ball.WasHit)
        {
            Pass("stadium crowd figure hit dive");
            return;
        }

        if (Time.time - startTime > 16f)
        {
            string status = Director != null && Director.Fielders != null ? Director.Fielders.Status : "no-pack";
            bool chase = Director != null && Director.Fielders != null && Director.Fielders.ChaseEnabled;
            bool inPlay = Director != null && Director.BallInPlay;
            Vector3 ballPos = Director != null && Director.Ball != null ? Director.Ball.transform.position : Vector3.zero;
            Vector3 fielderPos = Vector3.zero;
            if (Director != null && Director.Fielders != null && Director.Fielders.Fielders != null && Director.Fielders.Fielders.Length > 0 && Director.Fielders.Fielders[5] != null)
            {
                fielderPos = Director.Fielders.Fielders[5].transform.position;
            }

            Fail($"timeout stadium={stadium} crowd={crowd} figure={figure} hit={(Director != null && Director.Ball != null && Director.Ball.WasHit)} dive={dove} chase={chase} inPlay={inPlay} status={status} outcome={(Director != null ? Director.LastOutcome : "")} ball={ballPos} fineLeg={fielderPos} dt={Time.deltaTime:F4}");
        }
    }

    void Pass(string detail)
    {
        finished = true;
        WriteResult("PASS " + detail);
        Debug.Log("PHASE3_SELFTEST_PASS " + detail);
        ExitEditor(0);
    }

    void Fail(string detail)
    {
        finished = true;
        WriteResult("FAIL " + detail);
        Debug.LogError("PHASE3_SELFTEST_FAIL " + detail);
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
