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
            Assert(!BoundaryDetector.CrossedEllipse(new Vector3(0f, 1f, 0f), new Vector3(10f, 1f, -10f), 70f, 65f), "ellipse inside");
            Assert(BoundaryDetector.CrossedEllipse(new Vector3(0f, 1f, -60f), new Vector3(0f, 1f, -70f), 70f, 65f), "ellipse cross");
            Assert(GameObject.Find("StrikePark") != null, "strike park");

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
            GameObject batter = GameObject.Find("Batter");
            Assert(batter != null, "batter object");
            Assert(batter.transform.position.z > 6f, "batter at batting end");
            GameObject batterModel = GameObject.Find("BatterModel");
            Assert(batterModel != null, "batter model");
            SkinnedMeshRenderer[] skins = batterModel.GetComponentsInChildren<SkinnedMeshRenderer>();
            bool visible = false;
            Bounds bounds = new Bounds(batterModel.transform.position, Vector3.zero);
            for (int i = 0; i < skins.Length; i++)
            {
                if (skins[i] != null && skins[i].enabled)
                {
                    visible = true;
                    bounds.Encapsulate(skins[i].bounds);
                }
            }

            Assert(visible, "batter visible");
            Assert(bounds.size.y > 1.4f && bounds.size.y < 2.4f, "batter height " + bounds.size.y.ToString("0.00"));
            Assert(bounds.min.y > -0.2f && bounds.min.y < 0.28f, "batter grounded " + bounds.min.y.ToString("0.00"));
            ShotDirectionController aim = gameObject.AddComponent<ShotDirectionController>();
            aim.ResetAim();
            Assert(aim.HasAim, "default aim");
            Assert(aim.WorldDirection.z < -0.9f, "straight aim");
            aim.SetDirection(ShotDirection.CoverDrive, ShotIntent.Ground, false);
            Assert(aim.WorldDirection.x > 0.4f, "cover aim");
            foreach (ShotDirection sector in Enum.GetValues(typeof(ShotDirection)))
            {
                Vector3 vector = ShotDirectionController.LocalVector(sector);
                Assert(ShotDirectionController.Classify(vector.x, vector.z) == sector, "sector round trip " + sector);
                foreach (ShotIntent intent in Enum.GetValues(typeof(ShotIntent)))
                    Assert(!string.IsNullOrEmpty(V11BatterMotion.ClipFor(sector, intent)), "clip mapping " + sector);
            }
            var first = new BatterCard { Id = "a", Name = "First" };
            var partner = new BatterCard { Id = "b", Name = "Partner" };
            var third = new BatterCard { Id = "c", Name = "Replacement" };
            board.BeginInnings(new[] { first, partner, third });
            for (int i = 0; i < 5; i++) board.RecordBall("0", 0, true, false, "");
            board.RecordBall("W", 0, true, true, "Bowled");
            Assert(board.BringNextBatter() == third, "replacement identity");
            Assert(first.Out && board.Striker == partner && board.NonStriker == third, "sixth-ball wicket preserves partner");
            if (Resources.Load<GameObject>(V11BatterMotion.ResourcePath) != null)
            {
                var names = new System.Collections.Generic.HashSet<string>();
                foreach (AnimationClip clip in Resources.LoadAll<AnimationClip>(V11BatterMotion.ResourcePath))
                {
                    string name = clip.name;
                    int separator = name.LastIndexOf('|');
                    names.Add(separator >= 0 ? name.Substring(separator + 1) : name);
                }
                Assert(names.Contains("Batting_Ready_V11"), "approved ready clip");
                foreach (ShotDirection sector in Enum.GetValues(typeof(ShotDirection)))
                    foreach (ShotIntent intent in Enum.GetValues(typeof(ShotIntent)))
                        Assert(names.Contains(V11BatterMotion.ClipFor(sector, intent)), "mapped clip exists " + sector);
            }
            Pass("rules directions boundary scoreboard model crease V11 mapping wicket-over-end");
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
