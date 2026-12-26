using System;
using UnityEngine;

// Not a score-forcing mock: exercise six actual deliveries, including
// attempted strokes and run calls. Run from the generated scene with
// -cricketRealismOverTest; nonzero exit means the vertical slice failed.
[DefaultExecutionOrder(500)]
public sealed class RealismOverSmokeTest : MonoBehaviour
{
    public BallPrototypeDirector Director;
    float start;
    int lastBalls;
    bool swing, requested, finished;
    public static bool ShouldRun() => Array.Exists(Environment.GetCommandLineArgs(),
        a => a.Equals("-cricketRealismOverTest",StringComparison.OrdinalIgnoreCase));
    void Start() { start=Time.realtimeSinceStartup; UnityEngine.Random.InitState(1841); }
    void Update()
    {
        if (finished || Director == null) return;
        var d=Director;
        if (Time.realtimeSinceStartup-start>260f) { Result(false,"timeout"); return; }
        if (d.Sequence == null) { Result(false,"missing delivery sequence"); return; }
        if (d.Bat == null || d.Bat.Motion == null || !d.Bat.Motion.Ready)
        { Result(false,"approved V11 asset missing"); return; }
        var role=d.BowlerActor != null ? d.BowlerActor.GetComponentInChildren<AthleteMotion>() : null;
        if (role == null || !role.Ready) { Result(false,"role FBX missing"); return; }
        if (d.BallsBowled != lastBalls)
        {
            if (d.BallsBowled != lastBalls+1 || d.Scoreboard == null ||
                d.Scoreboard.Balls != d.BallsBowled || d.Scoreboard.TeamRuns != d.Runs)
            { Result(false,"duplicate or inconsistent ball score"); return; }
            lastBalls=d.BallsBowled;
            Debug.Log("REALISM_DELIVERY "+lastBalls+" "+d.LastOutcome+" "+d.ScoreText);
            swing=requested=false;
        }
        if (d.InningsOver)
        { Result(lastBalls==6,"six legal balls, score "+d.ScoreText); return; }
        if (d.WaitingForNextBall && !d.PresentationBusy && !d.EnteringBatter && !d.ResettingDelivery)
        {
            if (!d.Ball.IsHeld || d.Ball.OwnerSocket == null ||
                Vector3.Distance(d.Ball.transform.position,d.Ball.OwnerSocket.position)>.08f)
            { Result(false,"ready state without bowler hand possession"); return; }
            d.BowlNext();
            return;
        }
        if (d.PreparingDelivery && !d.Ball.IsHeld)
        { Result(false,"ball released before bowling action"); return; }
        if (d.DeliveryLive && d.Ball.IsHeld)
        { Result(false,"live delivery still attached"); return; }
        if (d.DeliveryLive && !swing && d.Timing01>=.46f)
        {
            swing=true;
            var direction=lastBalls%2==0 ? ShotDirection.StraightDrive : ShotDirection.CoverDrive;
            var intent=lastBalls%3==1 ? ShotIntent.Lofted : ShotIntent.Ground;
            d.ShotDirection.SetDirection(direction,intent,false);
            d.Bat.TrySwing(.85f,d.Bat.DurationFor(direction,intent),ShotDirectionController.ToLegacy(direction,intent),direction,intent,d.ShotDirection.WorldDirection);
        }
        if (d.BallInPlay && !requested && !d.Bat.IsSwinging)
        { requested=true; d.Runners?.RequestRun(); }
    }
    void Result(bool pass,string reason)
    {
        finished=true;
        if (pass) Debug.Log("REALISM_OVER_PASS "+reason); else Debug.LogError("REALISM_OVER_FAIL "+reason);
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(pass?0:1);
#else
        Application.Quit(pass?0:1);
#endif
    }
}
