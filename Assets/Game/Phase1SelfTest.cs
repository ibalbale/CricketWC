using System;
using System.IO;
using UnityEngine;

[DefaultExecutionOrder(50)]
public class Phase1SelfTest : MonoBehaviour
{
    public BallPrototypeDirector Director;

    float startTime;
    bool swung;
    bool finished;

    public static bool ShouldRun()
    {
        foreach (string arg in Environment.GetCommandLineArgs())
        {
            if (string.Equals(arg, "-cricketSelfTest", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    void Start()
    {
        startTime = Time.time;
        Debug.Log("PHASE1_SELFTEST_START");
        if (Director != null)
        {
            Director.BowlNext();
        }
    }

    void FixedUpdate()
    {
        TryAutoSwing();
    }

    void Update()
    {
        if (finished || Director == null || Director.Ball == null)
        {
            return;
        }

        TryAutoSwing();

        if (Director.Ball.BounceCount > 0 && Director.Ball.WasHit)
        {
            Pass("bounce-and-hit");
            return;
        }

        if (Time.time - startTime > 8f)
        {
            Fail($"timeout bounce={Director.Ball.BounceCount} hit={Director.Ball.WasHit} outcome={Director.LastOutcome} z={Director.Ball.transform.position.z:F2} live={Director.DeliveryLive}");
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

        if (Director.Ball.transform.position.z < PitchDimensions.BatterCrease.z - 1.15f)
        {
            return;
        }

        swung = true;
        Director.Bat.TrySwing(1f, 0.28f);
    }

    void Pass(string detail)
    {
        finished = true;
        WriteResult("PASS " + detail);
        Debug.Log("PHASE1_SELFTEST_PASS " + detail);
        ExitEditor(0);
    }

    void Fail(string detail)
    {
        finished = true;
        WriteResult("FAIL " + detail);
        Debug.LogError("PHASE1_SELFTEST_FAIL " + detail);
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
