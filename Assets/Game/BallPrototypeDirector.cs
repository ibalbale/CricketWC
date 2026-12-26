using UnityEngine;
using UnityEngine.InputSystem;

public class BallPrototypeDirector : MonoBehaviour
{
    public CricketBall Ball;
    public BatSwing Bat;
    public StumpWicket Wicket;
    public TimingMeterHud Hud;
    public BatterControl BatterControl;
    public BowlerControl Bowler;
    public MatchCameraDirector Cameras;
    public FielderPack Fielders;
    public BatterRun Runners;
    public StumpWicket BowlerWicket;
    public BoundaryDetector Boundary;
    public ShotDirectionController ShotDirection;
    public ShotRadarController Radar;
    public ScoreboardManager Scoreboard;
    public CrowdReactionManager Crowd;
    public CameraManager PresentationCamera;
    public ReplayManager Replay;
    public AudioManager Audio;
    public BattingController Batting;
    public PlayerEntryExitController Walk;
    public PlayerCelebrationController Celebration;
    public Transform BatterActor;
    public Transform BowlerActor;
    public bool NoBall;

    public float Timing01 { get; private set; }
    public string StatusText { get; private set; } = "Press Space to bowl";
    public string HelpText { get; private set; } = "The ball comes from the far end toward the batter. Watch it bounce, then swing.";
    public string LastOutcome { get; private set; } = "";
    public bool DeliveryLive { get; private set; }
    public bool WaitingForNextBall { get; private set; }
    public bool BallInPlay { get; private set; }
    public PlayRole Role { get; private set; } = PlayRole.Batting;
    public float LastBowlLineX { get; private set; }
    public int Runs { get; private set; }
    public int Wickets { get; private set; }
    public int BallsBowled { get; private set; }
    public bool InningsOver { get; private set; }
    public const int OversLimit = 1;
    public DeliverySequence Sequence;
    public bool PreparingDelivery => Sequence != null && Sequence.Preparing;
    public bool ResettingField => Fielders != null && Fielders.Recovering;
    public bool ResettingDelivery => (Sequence != null && Sequence.Returning) || ResettingField;
    bool LegacyTest => Phase1SelfTest.ShouldRun() || Phase1LoftTest.ShouldRun() ||
        Phase2SelfTest.ShouldRun() || Phase3SelfTest.ShouldRun() || Phase4SelfTest.ShouldRun();
    public BatterCard IncomingBatter { get; private set; }
    public bool WicketPresentation => PresentationBusy && IsDismissal(pendingOutcome);
    public string ScoreText => Scoreboard != null
        ? "Harbor Kings " + Scoreboard.TeamRuns + "/" + Scoreboard.Wickets + "   Overs " + Scoreboard.OversText + "/" + OversLimit
        : "Harbor Kings " + Runs + "/" + Wickets + "   Overs " + (BallsBowled / 6) + "." + (BallsBowled % 6) + "/" + OversLimit;
    public bool PresentationBusy { get; private set; }
    float presentationUntil;
    string pendingOutcome = "";
    public bool BatterSafe => Runners == null || Runners.BatterSafe;
    public Vector3 RunOutTarget => Runners != null ? Runners.TargetStumps : PitchDimensions.BowlerStumps;
    public string DeliveryText => Bowler != null ? Bowler.Kind.ToString() : "Medium";

    float deliveryStart;
    float hitTime;
    bool swingConsumed;
    bool aiSwung;
    bool enteringBatter;
    bool pendingRun;
    public bool CanMoveBatter => Role == PlayRole.Batting && !InningsOver && !PresentationBusy &&
        !enteringBatter && !BallInPlay && (WaitingForNextBall || DeliveryLive || PreparingDelivery) &&
        !swingConsumed && (Bat == null || !Bat.IsSwinging);
    public bool EnteringBatter => enteringBatter;

    void Start()
    {
        if (Bat != null)
        {
            Bat.Bind(this);
        }

        if (Hud != null)
        {
            Hud.Director = this;
        }

        WaitingForNextBall = true;
        DeliveryLive = false;
        BallInPlay = false;
        if (Scoreboard != null)
        {
            Scoreboard.BeginInnings(BuildOrder());
        }

        ApplyRole();
        if (ShotDirection != null)
        {
            ShotDirection.Locked = false;
            ShotDirection.ResetAim();
            ShotDirection.HumanControl = Role == PlayRole.Batting;
        }

        StatusText = Role == PlayRole.Batting ? "Press Space to bowl" : "Set line and length, then Space to bowl";
        HelpText = HelpForIdle();
        Ball.ResetBall(PitchDimensions.BowlerRelease);
        Ball.HideDeadBall();
        if (!LegacyTest && BowlerActor != null)
        {
            Sequence = gameObject.AddComponent<DeliverySequence>();
            Sequence.Director = this;
            Sequence.Initialize();
        }
    }

    void Update()
    {
        if (WasRolePressed() && WaitingForNextBall && !PresentationBusy && !enteringBatter && !InningsOver)
        {
            SetRole(Role == PlayRole.Batting ? PlayRole.Bowling : PlayRole.Batting);
            return;
        }

        if (WasResetPressed() && !BallInPlay && !PreparingDelivery && !ResettingDelivery && !PresentationBusy && !enteringBatter)
        {
            ResetInnings();
            BowlNext();
            return;
        }

        if (BatterControl != null)
            BatterControl.CanMove = CanMoveBatter;

        if (PresentationBusy)
        {
            if (Walk != null && Walk.Leaving && !Walk.Reacting && PresentationCamera != null &&
                PresentationCamera.Sequence != "walkoff") PresentationCamera.PlayWalkOff(BatterActor);
            // A wicket exit must reach the pavilion before the replacement
            // actor is introduced, even when skipping the camera replay.
            if ((WasPlayPressed() || WasSkipPressed() || Time.time >= presentationUntil)
                && (Walk == null || !Walk.Busy))
                EndPresentation();

            return;
        }

        if (InningsOver) return;

        if (enteringBatter)
        {
            if (Walk != null && Walk.Busy) return;
            enteringBatter = false;
            if (PresentationCamera != null) PresentationCamera.Restore();
            if (Runners != null) Runners.CaptureHomes();
            RefreshBattingPair();
            swingConsumed = false;
            StatusText = (IncomingBatter != null ? IncomingBatter.Name : "New batter") + " ready — Space to bowl";
            IncomingBatter = null;
            HelpText = HelpForIdle();
            if (Radar != null && Role == PlayRole.Batting) Radar.Show();
            return;
        }

        if (PreparingDelivery)
        {
            if (ShotDirection != null) ShotDirection.ReadInput();
            return;
        }

        if (ResettingDelivery)
        {
            StatusText = "Players returning to position";
            return;
        }

        if (WaitingForNextBall)
        {
            if (StatusText == "Players returning to position") StatusText = "Bowler ready — Space to bowl";
            if (Radar != null && Role == PlayRole.Batting) Radar.Show();
            if (WasPlayPressed())
            {
                BowlNext();
            }

            return;
        }

        if (BallInPlay)
        {
            TickFielding();
            return;
        }

        if (!DeliveryLive || Ball == null)
        {
            return;
        }

        if (ShotDirection != null && !swingConsumed) ShotDirection.ReadInput();
        Timing01 = ComputeTiming();
        TryPlayShot();
        TryAiShot();

        if (Ball.transform.position.z > PitchDimensions.HalfLength + 1.6f || Ball.transform.position.y < -1f)
        {
            FinishDelivery(Ball.WasHit ? "Runs" : "Beaten");
        }
        else if (Time.time - deliveryStart > 6f)
        {
            FinishDelivery(Ball.WasHit ? "Runs" : "Dead ball");
        }
    }

    public void SetRole(PlayRole role)
    {
        Role = role;
        ApplyRole();
        if (WaitingForNextBall)
        {
            StatusText = Role == PlayRole.Batting ? "Press Space to bowl" : "Set line and length, then Space to bowl";
            HelpText = HelpForIdle();
        }
    }

    public void BowlNext()
    {
        if (!WaitingForNextBall || PreparingDelivery || ResettingDelivery || PresentationBusy || enteringBatter || (Walk != null && Walk.Busy) || InningsOver) return;
        RefreshIdentity(BatterActor, Scoreboard != null ? Scoreboard.Striker : null);
        RefreshIdentity(Runners != null ? Runners.NonStriker : null, Scoreboard != null ? Scoreboard.NonStriker : null);
        LastOutcome = "";
        IncomingBatter = null;
        if (Scoreboard != null) Scoreboard.ClearBanner();
        WaitingForNextBall = false;
        DeliveryLive = false;
        BallInPlay = false;
        swingConsumed = false;
        aiSwung = false;
        pendingRun = false;
        if (Bat != null) Bat.ResetSwing();
        if (Audio != null) Audio.BeginDelivery();
        Timing01 = 0f;
        deliveryStart = Time.time;
        StatusText = "Bowler approaching";
        HelpText = Role == PlayRole.Batting
            ? "A/D or Alt+arrows move. Hold left/right to rotate aim; up/down aim straight/back. Shift loft, Ctrl defend, G ground. Space swings."
            : "Watch the delivery. The batter will try to play it.";

        if (Wicket != null)
        {
            Wicket.ResetWicket();
        }

        if (Fielders != null)
        {
            Fielders.ResetField(LegacyTest);
        }

        NoBall = false;
        if (Boundary != null)
        {
            Boundary.ResetDelivery();
        }

        if (ShotDirection != null)
        {
            ShotDirection.Locked = false;
            ShotDirection.HumanControl = Role == PlayRole.Batting;
        }

        if (Radar != null)
        {
            if (Role == PlayRole.Batting) Radar.Show(); else Radar.Hide();
        }

        if (Replay != null)
        {
            Replay.BeginRecord();
        }

        // Restore the runners first; then apply the player's chosen
        // crease x. Previously StopRun overwrote movement before every ball.
        if (Runners != null) Runners.StopRun();
        if (BatterControl != null) BatterControl.ResetStance();

        if (Walk != null && BatterActor != null)
        {
            Vector3 crease = BatterActor.position;
            crease.y = 0f;
            Walk.SnapToCrease(BatterActor, crease);
        }

        if (Runners != null)
        {
            Runners.CaptureHomes();
        }

        if (Wicket != null)
        {
            Wicket.ResetWicket();
        }

        if (BowlerWicket != null)
        {
            BowlerWicket.ResetWicket();
            BowlerWicket.SetArmed(false);
        }

        Vector3 bounce = Bowler != null ? Bowler.BouncePoint : new Vector3(0.02f, PitchDimensions.BallRadius, 1.4f);
        LastBowlLineX = bounce.x;
        DeliveryKind kind = Bowler != null ? Bowler.Kind : DeliveryKind.Medium;
        float speed = DeliverySpeed(kind, Bowler != null ? Bowler.Length01 : 0.62f) * (LegacyTest ? 1f : kind == DeliveryKind.Fast || kind == DeliveryKind.Bouncer || kind == DeliveryKind.Yorker ? 1.18f : 1f);
        if (Sequence == null || !Sequence.Begin(kind, bounce, speed, DeliverySpin(kind)))
            ReleaseDelivery(kind, PitchDimensions.BowlerRelease, bounce, speed, DeliverySpin(kind));
        if (Cameras != null && Role == PlayRole.Bowling)
        {
            Cameras.SetMode(MatchCameraMode.Bowler);
        }
        else if (Cameras != null && Cameras.Mode == MatchCameraMode.Bowler)
        {
            Cameras.ReturnToCrease(true);
        }
        else if (Cameras != null && Cameras.Mode == MatchCameraMode.Broadcast && Cameras.Broadcast != null)
        {
            // A new delivery begins only with a stable batting view.
            Cameras.Broadcast.FrameDelivery(false, true);
        }
    }

    public void ReleaseDelivery(DeliveryKind kind, Vector3 from, Vector3 bounce, float speed, Vector3 spin)
    {
        if (Ball == null || DeliveryLive || BallInPlay || WaitingForNextBall) return;
        Ball.ResetBall(from);
        Ball.DeliveryStyle = kind;
        Ball.SwingAcceleration = LegacyTest ? 0f : kind == DeliveryKind.Fast ? .45f : kind == DeliveryKind.Medium ? -.35f : 0f;
        Ball.Bowl(SolveDeliveryVelocity(from, bounce, speed), spin);
        deliveryStart = Time.time;
        DeliveryLive = true;
        StatusText = kind + " ball on its way";
    }

    public void NotifyBatContact(CricketBall ball, float quality)
    {
        NotifyBatContact(ball, quality, BatContactKind.Middle);
    }

    public void NotifyBatContact(CricketBall ball, float quality, BatContactKind contactKind)
    {
        if (!DeliveryLive || ball.WasHit)
        {
            return;
        }

        if (contactKind == BatContactKind.Miss)
        {
            return;
        }

        ShotKind shot = Bat != null ? Bat.LastShot : ShotKind.Drive;
        float align = 1f;
        if (Bat != null)
        {
            Vector3 target = Bat.ContactCenterFor(Bat.LastDirection, Bat.LastIntent);
            align = 1f - Mathf.Clamp01(Mathf.Abs(ball.transform.position.x - target.x) / 0.65f);
        }

        float contact = Mathf.Clamp01(quality * Mathf.Lerp(0.72f, 1f, align));
        if (contactKind == BatContactKind.Edge)
        {
            contact *= 0.62f;
        }
        Vector3 velocity = ShotVelocity(shot, contact);
        if (Batting != null && ShotDirection != null)
        {
            shot = Bat.LastShot;
            velocity = Batting.ResolveVelocity(contact, Ball.Body != null ? Ball.Body.linearVelocity.magnitude : 20f,
                LastBowlLineX, Bowler != null ? Bowler.BouncePoint.z : 4f, ball.transform.position.x, Bat.LastAim, Bat.LastIntent,
                Bat.LastDirection, ball.transform.position.y, Bat.ContactBatSpeed);
        }

        ball.Strike(velocity);
        if (Radar != null)
        {
            Radar.Hide();
        }

        if (Boundary != null)
        {
            Boundary.Arm();
        }

        MatchEvents.RaiseShotPlayed();
        DeliveryLive = false;
        BallInPlay = true;
        hitTime = Time.time;
        LastOutcome = ShotOutcome(shot, contact);
        StatusText = LastOutcome;
        HelpText = "R calls a run / another run; X cancels a queued run. C camera." ;
        if (Runners != null)
        {
            Runners.CaptureHomes();
            pendingRun = LegacyTest || Role == PlayRole.Bowling;
        }

        if (BowlerWicket != null)
        {
            BowlerWicket.SetArmed(true);
        }
    }

    public void NotifyStumpHit(CricketBall ball, StumpWicket hitWicket = null)
    {
        if (!DeliveryLive && !BallInPlay)
        {
            return;
        }

        if (!ball.WasHit)
        {
            if (NoBall)
            {
                FinishDelivery("No ball");
                return;
            }

            FinishDelivery("Bowled");
            return;
        }

        if (ball.ThrownByFielder && !BatterSafe && (hitWicket == null || Vector3.Distance(hitWicket.transform.position, RunOutTarget) < .4f))
        {
            FinishDelivery("Run out");
            return;
        }

        if (ball.ThrownByFielder)
        {
            return;
        }

        if (hitWicket == null || hitWicket == Wicket) FinishDelivery("Bowled");
    }

    public void NotifyFielded(string outcome)
    {
        if (!BallInPlay)
        {
            return;
        }

        FinishDelivery(outcome);
    }

    void TryPlayShot()
    {
        if (swingConsumed || Role != PlayRole.Batting || BatterControl == null || Bat == null)
        {
            return;
        }

        if (!BatterControl.ConsumeSwingPress())
        {
            return;
        }

        swingConsumed = true;
        float quality = 1f - Mathf.Abs(Timing01 - 0.5f) * 2f;
        if (ShotDirection != null)
        {
            ShotDirection.ReadInput();
            if (BatterControl.LegacyShotPressed)
            {
                ShotKind requested = BatterControl.SelectedShot;
                ShotDirection.SetDirection(requested == ShotKind.Cut ? global::ShotDirection.SquareCut :
                    requested == ShotKind.Pull ? global::ShotDirection.PullShot : global::ShotDirection.StraightDrive,
                    requested == ShotKind.Defend ? ShotIntent.Defensive : ShotDirection.Intent, ShotDirection.LeftHanded);
            }
            ShotKind selected = ShotDirectionController.ToLegacy(ShotDirection.Direction, ShotDirection.Intent);
            BatterControl.SelectShot(selected);
            ShotDirection.Locked = true;
            Bat.TrySwing(Mathf.Clamp01(quality), Bat.DurationFor(ShotDirection.Direction, ShotDirection.Intent), selected, ShotDirection.Direction,
                ShotDirection.Intent, ShotDirection.WorldDirection);
        }
        else Bat.TrySwing(Mathf.Clamp01(quality), Bat.SwingSeconds, BatterControl.SelectedShot);

        StatusText = quality > 0.82f ? "Perfect swing" : quality > 0.45f ? "Playable swing" : "Early or late swing";
    }

    void TryAiShot()
    {
        if (Role != PlayRole.Bowling || aiSwung || Bat == null || Ball == null)
        {
            return;
        }

        if (Timing01 < 0.46f)
        {
            return;
        }

        aiSwung = true;
        float quality = 0.62f;
        ShotKind shot = Ball.transform.position.x > 0.18f ? ShotKind.Cut : Ball.transform.position.x < -0.18f ? ShotKind.Pull : ShotKind.Drive;
        global::ShotDirection aiDirection = shot == ShotKind.Cut ? global::ShotDirection.SquareCut :
            shot == ShotKind.Pull ? global::ShotDirection.PullShot : global::ShotDirection.StraightDrive;
        if (ShotDirection != null)
        {
            ShotDirection.SetDirection(aiDirection, ShotIntent.Ground, ShotDirection.LeftHanded);
            ShotDirection.Locked = true;
        }
        Vector3 aim = ShotDirection != null ? ShotDirection.WorldDirection : Vector3.back;
        Bat.TrySwing(quality, Bat.DurationFor(aiDirection, ShotIntent.Ground), shot, aiDirection, ShotIntent.Ground, aim);
    }

    void TickFielding()
    {
        var keyboard = Keyboard.current;
        var pad = Gamepad.current;
        if (Runners != null && Role == PlayRole.Batting && !LegacyTest)
        {
            if ((keyboard != null && keyboard.rKey.wasPressedThisFrame) || (pad != null && pad.buttonWest.wasPressedThisFrame))
            {
                if (Bat != null && Bat.IsSwinging) pendingRun = true;
                else Runners.RequestRun();
            }
            if ((keyboard != null && keyboard.xKey.wasPressedThisFrame) || (pad != null && pad.buttonEast.wasPressedThisFrame))
            { pendingRun = false; Runners.CancelQueuedRun(); }
        }
        if (pendingRun && (Bat == null || !Bat.IsSwinging))
        {
            pendingRun = false;
            if (Runners != null) Runners.StartRun();
        }
        if (Fielders != null && !string.IsNullOrEmpty(Fielders.Status))
        {
            StatusText = Fielders.Status;
        }

        if (Time.time - hitTime > 14f)
        {
            FinishDelivery(Ball.WasHit ? "Runs" : LastOutcome);
        }
    }

    public void NotifyBoundary(int runs, string kind)
    {
        if (!BallInPlay)
        {
            return;
        }

        LastOutcome = kind;
        if (Crowd != null)
        {
            if (runs == 6)
            {
                Crowd.ReactSix();
            }
            else
            {
                Crowd.ReactFour();
            }
        }

        if (PresentationCamera != null)
        {
            PresentationCamera.PlayBoundary(runs == 6);
        }

        if (Celebration != null)
        {
            Celebration.AcknowledgeBoundary();
        }

        if (Scoreboard != null)
        {
            Scoreboard.ShowBanner(kind, 2.2f);
        }

        MatchEvents.RaiseBoundary(runs, kind);
        FinishDelivery(kind);
    }

    void FinishDelivery(string outcome)
    {
        if (!DeliveryLive && !BallInPlay)
        {
            return;
        }

        DeliveryLive = false;
        BallInPlay = false;
        WaitingForNextBall = true;
        LastOutcome = outcome;
        pendingOutcome = outcome;
        pendingRun = false;
        Timing01 = 0f;
        swingConsumed = false;
        if (Bat != null) Bat.ResetSwing();
        // Only the cinematic camera may follow the result. Stop physical
        // dead-ball motion so nothing drifts off scene between deliveries.
        if (Ball != null) Ball.HideDeadBall();
        if (Radar != null) Radar.Hide();
        if (ShotDirection != null) ShotDirection.Locked = false;
        if (Runners != null)
        {
            // Stop further movement once the score has been determined.
            Runners.CancelRun();
        }

        if (Replay != null)
        {
            Replay.StopRecord();
        }

        if (BowlerWicket != null)
        {
            BowlerWicket.SetArmed(false);
        }

        if (Bowler != null && Role == PlayRole.Batting && !LegacyTest)
        {
            // Same bowler profile throughout the over; vary line and length.
            Bowler.SetAim(Random.Range(.28f, .72f), Random.Range(.42f, .86f));
        }
        else if (Bowler != null && Role == PlayRole.Batting) Bowler.CycleKind();
        ApplyScore(outcome);
        bool dismissed = IsDismissal(outcome);
        bool boundary = outcome == "FOUR" || outcome == "SIX";
        if (!dismissed)
        {
            if (Runners != null) Runners.RestoreHomes(!boundary);
            if (BatterControl != null) BatterControl.ResetStance();
            if (!boundary && Bat != null && Bat.Animation != null) Bat.Animation.Play("stance", 0.2f);
            if (!boundary)
            {
                RefreshBattingPair();
                if (Cameras != null) Cameras.ReturnToCrease();
            }
        }
        BeginPresentation(outcome);
        if (!PresentationBusy && !InningsOver) BeginRecovery();
        if (InningsOver)
        {
            StatusText = "Innings over  " + ScoreText;
            HelpText = "Harbor Kings finished on " + Runs + " for " + Wickets + ". Press R to play again.";
            return;
        }

        StatusText = dismissed ? "Wicket — batter leaving the field" :
            outcome + "  —  Space to bowl again";
        HelpText = dismissed ? "The next batter will walk in before play resumes." : OutcomeHelp(outcome);
    }

    void ApplyScore(string outcome)
    {
        if (outcome != "No ball") BallsBowled++;
        int scored = 0;
        bool wicket = IsDismissal(outcome);
        if (outcome == "FOUR")
        {
            scored = 4;
        }
        else if (outcome == "SIX")
        {
            scored = 6;
        }
        else if (outcome == "No ball")
        {
            scored = 1;
        }
        else if (!wicket && (outcome.Contains("Timed") || outcome.Contains("Middled") || outcome.Contains("Edged") || outcome == "Returned" || outcome == "Runs"))
        {
            scored = Runners != null ? Runners.CompletedRuns : 0;
        }

        Runs += scored;
        if (wicket)
        {
            Wickets++;
        }

        if (Scoreboard != null)
        {
            string symbol = wicket ? "W" : outcome == "No ball" ? "nb" : scored.ToString();
            string batterName = Scoreboard.Striker != null ? Scoreboard.Striker.Name : "Batter";
            Scoreboard.RecordBall(symbol, scored, outcome != "No ball", wicket, outcome);
            if (wicket)
            {
                MatchEvents.RaiseWicket(outcome, batterName);
            }
        }

        if (Wickets >= 10 || BallsBowled >= OversLimit * 6 ||
            (Scoreboard != null && wicket && !Scoreboard.CanBringNext))
        {
            InningsOver = true;
        }
    }

    void BeginPresentation(string outcome)
    {
        if (Phase1SelfTest.ShouldRun() || Phase1LoftTest.ShouldRun() || Phase2SelfTest.ShouldRun() || Phase3SelfTest.ShouldRun() || Phase4SelfTest.ShouldRun())
        {
            if (PresentationCamera != null) PresentationCamera.Restore();
            if (IsDismissal(outcome) && !InningsOver && Scoreboard != null)
                Scoreboard.BringNextBatter();
            RefreshBattingPair();
            return;
        }

        bool notable = outcome == "FOUR" || outcome == "SIX" || IsDismissal(outcome);
        if (!notable)
        {
            if (Crowd != null)
            {
                Crowd.Ambient();
            }

            return;
        }

        PresentationBusy = true;
        presentationUntil = Time.time + 3.2f;
        if (IsDismissal(outcome))
        {
            if (Crowd != null)
            {
                Crowd.ReactWicket();
            }

            if (PresentationCamera != null)
            {
                PresentationCamera.PlayWicket();
            }

            if (Celebration != null)
            {
                Celebration.CelebrateWicket();
            }

            if (Walk != null && BatterActor != null)
            {
                Walk.WalkOff(BatterActor);
            }

            if (Scoreboard != null)
            {
                Scoreboard.ShowBanner("WICKET", 2.4f);
            }
        }
    }

    void EndPresentation()
    {
        PresentationBusy = false;
        if (PresentationCamera != null)
        {
            PresentationCamera.Restore();
        }

        if (Replay != null)
        {
            Replay.Skip();
        }

        if (Crowd != null)
        {
            Crowd.Ambient();
        }

        if (IsDismissal(pendingOutcome) && Scoreboard != null && !InningsOver)
        {
            BatterCard next = Scoreboard.BringNextBatter();
            if (next != null)
            {
                // The striker has departed; restore both crease positions.
                // At the end of an over the surviving partner takes strike
                // and the incoming player must walk to the non-striker end.
                if (Runners != null) Runners.RestoreHomes(true);
                if (BatterActor != null) BatterActor.gameObject.SetActive(true);
                if (Runners != null && Runners.NonStriker != null) Runners.NonStriker.gameObject.SetActive(true);
                if (BatterControl != null) BatterControl.ResetChosenPosition();
                RefreshBattingPair();
                if (Runners != null) Runners.CaptureHomes();
                bool atStrikerEnd = Scoreboard.Striker == next;
                Transform actor = atStrikerEnd || Runners == null ? BatterActor : Runners.NonStriker;
                IncomingBatter = next;
                if (Walk != null && actor != null)
                {
                    Vector3 destination = actor.position;
                    Quaternion facing = actor.rotation;
                    enteringBatter = true;
                    Walk.WalkIn(actor, destination, facing);
                    if (PresentationCamera != null) PresentationCamera.PlayIncoming(actor);
                    StatusText = next.Name + " is coming in";
                    HelpText = atStrikerEnd ? "Taking strike" : "Walking to the non-striker's end";
                }
                else
                {
                    IncomingBatter = null;
                    StatusText = "New batter ready — Space to bowl";
                    HelpText = HelpForIdle();
                }
            }
        }

        if (!InningsOver) BeginRecovery();
        if (!enteringBatter && !InningsOver)
        {
            RefreshBattingPair();
            if (Bat != null && Bat.Animation != null) Bat.Animation.Play("stance", 0.2f);
            if (Radar != null && Role == PlayRole.Batting) Radar.Show();
        }
    }

    void BeginRecovery()
    {
        if (LegacyTest) return;
        if (Sequence != null) Sequence.BeginReturn();
        if (Fielders != null) Fielders.BeginRecovery();
    }

    static bool IsDismissal(string outcome) => outcome == "Bowled" || outcome == "Caught" || outcome == "Run out";

    void RefreshBattingPair()
    {
        if (Scoreboard == null) return;
        RefreshIdentity(BatterActor, Scoreboard.Striker);
        RefreshIdentity(Runners != null ? Runners.NonStriker : null, Scoreboard.NonStriker);
    }

    void RefreshIdentity(Transform actor, BatterCard card)
    {
        if (actor == null || card == null) return;
        CricketPlayerController player = actor.GetComponentInChildren<CricketPlayerController>(true);
        if (player == null || player.Attributes == null || player.Attributes.PlayerId == card.Id) return;
        var team = PlayerCatalog.LoadTeam("harbor-kings");
        int index = team.FindIndex(p => p.id == card.Id);
        if (index < 0) return;
        CatalogPlayer record = team[index];
        player.Attributes.Apply(record, index + 1);
        if (player.Customization != null)
        {
            var custom = player.Customization;
            Color skin = record.appearance != null ? PlayerCatalog.SkinColor(record.appearance.skinTone) : custom.Skin;
            custom.Apply(custom.Primary, custom.Secondary, skin, record.familyName.ToUpperInvariant(), index + 1);
        }
        if (actor == BatterActor && ShotDirection != null)
            ShotDirection.LeftHanded = player.GetComponent<V11BatterMotion>() == null && player.Attributes.LeftHanded;
    }

    void ResetInnings()
    {
        if (Sequence != null) Sequence.CancelAndReset();
        if (Fielders != null) Fielders.ResetField(true);
        WaitingForNextBall = true;
        DeliveryLive = BallInPlay = false;
        Runs = 0;
        Wickets = 0;
        BallsBowled = 0;
        InningsOver = false;
        PresentationBusy = false;
        enteringBatter = false;
        IncomingBatter = null;
        pendingOutcome = "";
        pendingRun = false;
        swingConsumed = false;
        if (PresentationCamera != null) PresentationCamera.Restore();
        if (Bat != null) Bat.ResetSwing();
        if (Runners != null)
        {
            Runners.RestoreHomes(true);
            if (Runners.NonStriker != null) Runners.NonStriker.gameObject.SetActive(true);
        }
        if (BatterControl != null) BatterControl.ResetChosenPosition();
        if (Walk != null && BatterActor != null)
            Walk.SnapToCrease(BatterActor, PitchDimensions.BatterCrease + new Vector3(BatterControl != null ? BatterControl.DefaultX : -0.7f, 0f, 0.05f));
        if (Scoreboard != null)
        {
            Scoreboard.BeginInnings(BuildOrder());
        }
        RefreshBattingPair();
        if (Runners != null) Runners.CaptureHomes();
    }

    System.Collections.Generic.List<BatterCard> BuildOrder()
    {
        System.Collections.Generic.List<BatterCard> cards = new System.Collections.Generic.List<BatterCard>();
        System.Collections.Generic.List<CatalogPlayer> players = PlayerCatalog.LoadTeam("harbor-kings");
        int count = Mathf.Min(11, players.Count);
        for (int i = 0; i < count; i++)
        {
            cards.Add(new BatterCard { Id = players[i].id, Name = players[i].displayName });
        }

        if (cards.Count == 0)
        {
            cards.Add(new BatterCard { Id = "hk-01", Name = "Elias Venn" });
            cards.Add(new BatterCard { Id = "hk-02", Name = "Tomas Calder" });
        }

        return cards;
    }

    void ApplyRole()
    {
        if (BatterControl != null)
        {
            BatterControl.HumanControl = Role == PlayRole.Batting;
        }

        if (Bowler != null)
        {
            Bowler.HumanControl = Role == PlayRole.Bowling;
        }

        if (ShotDirection != null)
        {
            ShotDirection.HumanControl = Role == PlayRole.Batting;
        }
    }

    string HelpForIdle()
    {
        if (Role == PlayRole.Bowling)
        {
            return "You are bowling. A/D sets line, W/S sets length, Q changes delivery type. Space bowls. B switches back to batting. C cycles cameras.";
        }

        return "A/D or Alt+left/right moves. Hold left/right to rotate aim; up/down straight/back, diagonals or numpad aim. Shift loft, Ctrl defend, G ground. Space bowls/swings; C camera.";
    }

    static Vector3 ShotVelocity(ShotKind shot, float quality)
    {
        float power = Mathf.Lerp(7f, 26f, quality);
        switch (shot)
        {
            case ShotKind.Defend:
                return new Vector3(Mathf.Lerp(-1.2f, 1.2f, quality), 0.6f, -Mathf.Lerp(3.5f, 7f, quality));
            case ShotKind.Pull:
                return new Vector3(-Mathf.Lerp(8f, 18f, quality), Mathf.Lerp(2.2f, 5.4f, quality), -power * 0.35f);
            case ShotKind.Cut:
                return new Vector3(Mathf.Lerp(8f, 18f, quality), Mathf.Lerp(1.4f, 3.6f, quality), -power * 0.28f);
            default:
                return new Vector3(Mathf.Lerp(-6f, 4f, quality), Mathf.Lerp(2.5f, 7.5f, quality), -power);
        }
    }

    static string ShotOutcome(ShotKind shot, float quality)
    {
        string name = shot.ToString();
        if (quality > 0.82f)
        {
            return "Middled " + name.ToLowerInvariant();
        }

        if (quality > 0.45f)
        {
            return "Timed " + name.ToLowerInvariant();
        }

        return "Edged " + name.ToLowerInvariant();
    }

    string OutcomeHelp(string outcome)
    {
        switch (outcome)
        {
            case "Bowled":
                return "The ball hit the stumps. That is out. Press Space for the next ball.";
            case "Beaten":
                return "The ball beat the bat and missed the stumps. Press Space for the next ball.";
            case "Caught":
                return "A fielder caught the ball before it bounced. That is out. Press Space for the next ball.";
            case "Run out":
                return "The throw broke the stumps while the batter was out of the crease. Press Space for the next ball.";
            case "Returned":
                return "The batter made the crease. Press Space for the next ball.";
            case "Run out chance missed":
                return "The throw missed the stumps. Press Space for the next ball.";
            default:
                return "Press Space for the next ball. B switches batting and bowling. C cycles cameras.";
        }
    }

    static float DeliverySpeed(DeliveryKind kind, float length01)
    {
        switch (kind)
        {
            case DeliveryKind.Fast:
                return 26.5f;
            case DeliveryKind.OffSpin:
            case DeliveryKind.LegSpin:
                return 16.5f;
            case DeliveryKind.Yorker:
                return 24f;
            case DeliveryKind.Bouncer:
                return 25f;
            default:
                return Mathf.Lerp(18.5f, 22.5f, length01);
        }
    }

    // Solve the actual trajectory to the selected bounce point, rather than
    // treating the ball as if gravity did not exist until after release.
    public static Vector3 SolveDeliveryVelocity(Vector3 release, Vector3 bounce, float horizontalSpeed)
    {
        Vector3 flat = bounce - release;
        flat.y = 0f;
        float t = Mathf.Max(0.08f, flat.magnitude / Mathf.Max(1f, horizontalSpeed));
        Vector3 velocity = flat / t;
        velocity.y = (bounce.y - release.y - 0.5f * Physics.gravity.y * t * t) / t;
        return velocity;
    }

    static float DeliveryLift(DeliveryKind kind)
    {
        switch (kind)
        {
            case DeliveryKind.Bouncer:
                return 1.4f;
            case DeliveryKind.Yorker:
                return -1.1f;
            case DeliveryKind.OffSpin:
            case DeliveryKind.LegSpin:
                return 0.4f;
            default:
                return -0.6f;
        }
    }

    static Vector3 DeliverySpin(DeliveryKind kind)
    {
        switch (kind)
        {
            case DeliveryKind.OffSpin:
                return new Vector3(4f, 22f, 0f);
            case DeliveryKind.LegSpin:
                return new Vector3(4f, -22f, 0f);
            case DeliveryKind.Fast:
                return new Vector3(10f, 1f, 6f);
            default:
                return new Vector3(18f, 2f, 0f);
        }
    }

    float ComputeTiming()
    {
        // The baked shot's contact key is about 45–48% through its duration.
        // Predict arrival at the contact gate rather than using a fixed
        // pitch-distance midpoint, which was too early for fast deliveries.
        if (Ball == null || Ball.Body == null || Bat == null) return 0f;
        global::ShotDirection direction = ShotDirection != null ? ShotDirection.Direction : global::ShotDirection.StraightDrive;
        ShotIntent intent = ShotDirection != null ? ShotDirection.Intent : ShotIntent.Ground;
        Vector3 contact = Bat.ContactCenterFor(direction, intent);
        float lead = Bat.DurationFor(direction, intent) * Bat.ContactPhaseFor(direction, intent);
        return EstimateTiming(Ball.transform.position.z, Ball.Body.linearVelocity.z, contact.z, lead);
    }

    public static float EstimateTiming(float ballZ, float forwardSpeed, float contactZ, float lead)
    {
        if (forwardSpeed <= 0.1f) return ballZ >= contactZ ? 1f : 0f;
        float untilContact = (contactZ - ballZ) / forwardSpeed;
        // Broad, speed-independent input window; center is the actual
        // estimated arrival minus the selected playback lead time.
        return Mathf.Clamp01(0.5f + (lead - untilContact) / 0.90f);
    }

    static bool WasPlayPressed()
    {
        Keyboard keyboard = Keyboard.current;
        Mouse mouse = Mouse.current;
        Gamepad pad = Gamepad.current;
        bool space = keyboard != null && keyboard.spaceKey.wasPressedThisFrame;
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
        bool south = pad != null && pad.buttonSouth.wasPressedThisFrame;
        return space || click || south;
    }

    static bool WasSkipPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.escapeKey.wasPressedThisFrame;
    }

    static bool WasResetPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && (keyboard.f5Key.wasPressedThisFrame || keyboard.rKey.wasPressedThisFrame);
    }

    static bool WasRolePressed()
    {
        Keyboard keyboard = Keyboard.current;
        Gamepad pad = Gamepad.current;
        bool key = keyboard != null && keyboard.bKey.wasPressedThisFrame;
        bool select = pad != null && pad.selectButton.wasPressedThisFrame;
        return key || select;
    }
}
