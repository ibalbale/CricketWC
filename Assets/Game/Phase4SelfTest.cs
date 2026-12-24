using System;
using System.IO;
using UnityEngine;

public class Phase4SelfTest : MonoBehaviour
{
    public BallPrototypeDirector Director;

    public static bool ShouldRun()
    {
        foreach (string arg in Environment.GetCommandLineArgs())
        {
            if (string.Equals(arg, "-cricketPhase4Test", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    void Start()
    {
        try
        {
            Assert(ShotDirectionController.Classify(0f, -1f) == ShotDirection.StraightDrive, "straight");
            Assert(ShotDirectionController.Classify(1f, -1f) == ShotDirection.CoverDrive, "cover");
            Assert(ShotDirectionController.Classify(1f, 0f) == ShotDirection.ExtraCoverDrive, "extra cover");
            Assert(ShotDirectionController.Classify(0.7f, 0.7f) == ShotDirection.SquareCut, "square cut");
            Assert(ShotDirectionController.Classify(0f, 1f) == ShotDirection.LateCut, "late cut");
            Assert(ShotDirectionController.Classify(-0.7f, 0.7f) == ShotDirection.LegGlance, "glance");
            Assert(ShotDirectionController.Classify(-1f, 0f) == ShotDirection.PullShot, "pull");
            Assert(ShotDirectionController.Classify(-0.5f, -1f) == ShotDirection.OnDrive, "on drive");
            Assert(BoundaryDetector.Classify(true) == "FOUR", "four class");
            Assert(BoundaryDetector.Classify(false) == "SIX", "six class");
            Assert(!BoundaryDetector.CrossedRope(new Vector3(0f, 1f, 0f), new Vector3(10f, 1f, -10f), 68f), "inside");
            Assert(BoundaryDetector.CrossedRope(new Vector3(0f, 1f, -60f), new Vector3(0f, 1f, -70f), 68f), "cross");
            Assert(BoundaryDetector.CrossedRope(new Vector3(0f, 8f, -67.2f), new Vector3(0f, 8f, -69.4f), 68f), "fast cross");

            ScoreboardManager board = gameObject.AddComponent<ScoreboardManager>();
            board.BeginInnings(null);
            board.RecordBall("4", 4, true, false, "");
            board.RecordBall("6", 6, true, false, "");
            board.RecordBall("W", 0, true, true, "Bowled");
            Assert(board.TeamRuns == 10, "team runs");
            Assert(board.Wickets == 1, "wickets");
            Assert(board.HistoryText.Contains("4") && board.HistoryText.Contains("6") && board.HistoryText.Contains("W"), "history");
            Assert(board.FallOfWickets.Contains("1-10"), "fow");

            GameObject radarObject = new GameObject("RadarTest");
            ShotRadarController radar = radarObject.AddComponent<ShotRadarController>();
            radar.SectorOpacity = 0.5f;
            Assert(Mathf.Abs(radar.SectorOpacity - 0.5f) < 0.001f, "radar opacity");

            bool model = Resources.Load<GameObject>("CricketPlayer") != null || GameObject.Find("BatterModel") != null;
            Assert(model, "player model");
            Pass("rules directions boundary scoreboard model");
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
    }

    static void Assert(bool condition, string label)
    {
        if (!condition)
        {
            throw new Exception(label);
        }
    }

    void Pass(string detail)
    {
        WriteResult("PASS " + detail);
        Debug.Log("PHASE4_SELFTEST_PASS " + detail);
        ExitEditor(0);
    }

    void Fail(string detail)
    {
        WriteResult("FAIL " + detail);
        Debug.LogError("PHASE4_SELFTEST_FAIL " + detail);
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
