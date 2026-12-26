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
            Assert(board.LastWicket.BatterName == "First" && board.LastWicket.Overs == "1.0", "wicket snapshot at over end");
            Assert(board.DisplayedOver == 1 && board.OverBalls.Count == 6, "completed over remains visible");
            Assert(board.BringNextBatter() == null, "replacement is idempotent");
            board.RecordBall("nb", 1, false, false, "");
            Assert(board.TeamRuns == 1 && board.Extras == 1 && partner.Runs == 0 && partner.Balls == 0 && board.Balls == 6, "no ball team extra only");
            Assert(board.DisplayedOver == 2 && board.OverBalls.Count == 1 && board.OverBalls[0] == "nb", "new over starts with extra");
            board.RecordBall("1", 1, true, false, "");
            Assert(board.Striker == third && partner.Runs == 1 && partner.Balls == 1, "odd run rotates strike");
            board.RecordBall("4", 4, true, false, "");
            Assert(third.Runs == 4 && third.Fours == 1 && third.Balls == 1 && board.PartnershipRuns == 6, "individual and partnership score");
            board.RecordBall("W", 0, true, true, "Caught");
            Assert(board.LastWicket.BatterName == "Replacement" && board.LastWicket.Runs == 4 && board.LastWicket.Balls == 2, "dismissed batting figures frozen");
            Assert(board.WicketFalls.Count == 2 && !board.CanBringNext && board.BringNextBatter() == null, "all out, no phantom batter");
            Assert(board.TeamRuns == 6 && board.OversText == "1.3", "innings totals");
            board.BeginInnings(new[] { first, partner, third });
            Assert(board.WicketFalls.Count == 0 && board.Extras == 0 && first.Balls == 0 && !first.Out && board.Striker == first && board.NonStriker == partner, "reset clears score and identities");
            Assert(PlayerCatalog.LoadTeam("harbor-kings").Count >= 11, "runtime batting roster");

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
            aim.ResetAim();
            aim.RotateAim(1f, 45f / aim.AimDegreesPerSecond, ShotIntent.Lofted);
            Assert(aim.Direction == ShotDirection.CoverDrive && aim.Intent == ShotIntent.Lofted, "45-degree rotated aim");
            aim.RotateAim(1f, 45f / aim.AimDegreesPerSecond, ShotIntent.Ground);
            Assert(aim.Direction == ShotDirection.ExtraCoverDrive, "90-degree rotated aim");
            aim.RotateAim(1f, 270f / aim.AimDegreesPerSecond, ShotIntent.Defensive);
            Assert(aim.Direction == ShotDirection.StraightDrive && aim.Intent == ShotIntent.Defensive, "360-degree rotation");
            aim.SetWorldAim(-1f, 1f, ShotIntent.Lofted);
            Assert(aim.Direction == ShotDirection.LegGlance && aim.WorldDirection.x < 0f && aim.WorldDirection.z > 0f, "diagonal aim");

            float perfect = BallPrototypeDirector.EstimateTiming(2f, 20f, 8f, 0.3f);
            Assert(Mathf.Abs(perfect - 0.5f) < 0.001f, "timing phase prediction");
            Assert(BallPrototypeDirector.EstimateTiming(-9f, 20f, 8f, 0.3f) == 0f, "early timing");
            Assert(BallPrototypeDirector.EstimateTiming(9f, 20f, 8f, 0.3f) > 0.75f, "late timing");
            Vector3 release = PitchDimensions.BowlerRelease;
            Vector3 bounce = new Vector3(0.1f, PitchDimensions.BallRadius, 4f);
            Vector3 delivery = BallPrototypeDirector.SolveDeliveryVelocity(release, bounce, 20f);
            float travel = (bounce.z - release.z) / delivery.z;
            Assert(Vector3.Distance(release + delivery * travel + Physics.gravity * (0.5f * travel * travel), bounce) < 0.002f, "predicted bounce point");
            Assert(BatSwing.TryContactCorridor(new Vector3(0f, .5f, 7f), new Vector3(0f, .5f, 9f), new Vector3(0f, .5f, 8f), .33f, .46f), "reachable contact");
            Assert(!BatSwing.TryContactCorridor(new Vector3(1f, .5f, 7f), new Vector3(1f, .5f, 9f), new Vector3(0f, .5f, 8f), .33f, .46f), "reject distant ball");
            Assert(!BatSwing.TryContactCorridor(new Vector3(0f, .5f, 7f), new Vector3(0f, .5f, 7.5f), new Vector3(0f, .5f, 8f), .33f, .46f), "reject ball before contact");

            if (Director != null && Director.BatterControl != null)
            {
                var control = Director.BatterControl;
                float startX = control.StanceX;
                float delta = startX < 0f ? 0.25f : -0.25f;
                control.Nudge(delta);
                float chosen = control.StanceX;
                Assert(Mathf.Abs(chosen - startX) > 0.1f, "crease movement");
                control.ResetStance();
                Assert(Mathf.Abs(control.Batter.position.x - chosen) < 0.001f, "crease persists through reset");
            }
            // Verify the actual imported legacy joints, when that model is
            // installed. The approved V11 striker takes a separate path.
            CheckRolePose(GameObject.Find("Bowler"), false);
            CheckRolePose(GameObject.Find("NonStriker"), true);
            Pass("rules directions boundary scoreboard model crease V11 mapping wicket-over-end continuous aim contact timing role poses");
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
    }

    static void CheckRolePose(GameObject actor, bool nonStriker)
    {
        Assert(actor != null, nonStriker ? "non-striker actor" : "bowler actor");
        var pose = actor.GetComponentInChildren<CricketPlayerAnimationController>();
        if (pose == null) return; // primitive fallback, no skeletal rig
        Assert(pose.HasRolePose && pose.NonStriker == nonStriker, "legacy role pose mapped");
        pose.Play("stance", .2f);
        pose.EvaluatePose();
        Transform rightHand = null, leftHand = null, rightShoulder = null, leftShoulder = null;
        foreach (Transform bone in actor.GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == "Hand.R") rightHand = bone;
            if (bone.name == "Hand.L") leftHand = bone;
            if (bone.name == "UpperArm.R") rightShoulder = bone;
            if (bone.name == "UpperArm.L") leftShoulder = bone;
        }
        Assert(rightHand != null && leftHand != null && rightShoulder != null && leftShoulder != null, "role arm chain");
        Assert(Vector3.Dot(rightHand.position - rightShoulder.position, pose.ModelRight) > .02f &&
            Vector3.Dot(leftHand.position - leftShoulder.position, -pose.ModelRight) > .02f, "both wrists clear of torso");
        Assert(rightHand.position.y < rightShoulder.position.y - .18f &&
            leftHand.position.y < leftShoulder.position.y - .18f, "relaxed idle elbows");
        if (nonStriker)
        {
            Assert(pose.SupportBat != null && pose.SupportBat.gameObject.activeSelf, "non-striker has independent bat");
            Vector3 grip = pose.SupportBat.TransformPoint(new Vector3(0, .40f, 0));
            Assert(Mathf.Min(Vector3.Distance(grip, rightHand.position), Vector3.Distance(grip, leftHand.position)) < .18f,
                "support bat at wrist");
            Assert(pose.SupportBat.GetComponentsInChildren<Collider>().Length == 0, "support bat no gameplay collider");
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
