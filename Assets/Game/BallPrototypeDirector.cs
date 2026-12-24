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
    public string ScoreText => "Harbor Kings " + Runs + "/" + Wickets + "   Overs " + (BallsBowled / 6) + "." + (BallsBowled % 6) + "/5";

    float deliveryStart;
    float hitTime;
    bool swingConsumed;
    bool aiSwung;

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
        ApplyRole();
        StatusText = Role == PlayRole.Batting ? "Press Space to bowl" : "Set line and length, then Space to bowl";
        HelpText = HelpForIdle();
        Ball.ResetBall(PitchDimensions.BowlerRelease);
    }

    void Update()
    {
        if (WasRolePressed() && WaitingForNextBall)
        {
            SetRole(Role == PlayRole.Batting ? PlayRole.Bowling : PlayRole.Batting);
            return;
        }

        if (WasResetPressed())
        {
            ResetInnings();
            BowlNext();
            return;
        }

        if (InningsOver)
        {
            return;
        }

        if (WaitingForNextBall)
        {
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

        Timing01 = ComputeTiming(Ball.transform.position.z);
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
        LastOutcome = "";
        WaitingForNextBall = false;
        DeliveryLive = true;
        BallInPlay = false;
        swingConsumed = false;
        aiSwung = false;
        Timing01 = 0f;
        deliveryStart = Time.time;
        StatusText = "Ball on its way";
        HelpText = Role == PlayRole.Batting
            ? "Move with A/D. 1 defend, 2 drive, 3 pull, 4 cut. Space plays the selected shot."
            : "Watch the delivery. The batter will try to play it.";

        if (Wicket != null)
        {
            Wicket.ResetWicket();
        }

        if (Fielders != null)
        {
            Fielders.ResetField();
        }

        if (BatterControl != null)
        {
            BatterControl.ResetStance();
        }

        Vector3 bounce = Bowler != null ? Bowler.BouncePoint : new Vector3(0.02f, PitchDimensions.BallRadius, 1.4f);
        LastBowlLineX = bounce.x;
        Ball.ResetBall(PitchDimensions.BowlerRelease);
        Vector3 toBounce = bounce - PitchDimensions.BowlerRelease;
        float speed = Mathf.Lerp(18.5f, 22.5f, Bowler != null ? Bowler.Length01 : 0.62f);
        Vector3 velocity = toBounce.normalized * speed;
        velocity.y -= 0.6f;
        Ball.Bowl(velocity, new Vector3(18f, 2f, 0f));

        if (Cameras != null && Role == PlayRole.Bowling)
        {
            Cameras.SetMode(MatchCameraMode.Bowler);
        }
        else if (Cameras != null && Cameras.Mode == MatchCameraMode.Bowler)
        {
            Cameras.SetMode(MatchCameraMode.Broadcast);
        }
    }

    public void NotifyBatContact(CricketBall ball, float quality)
    {
        if (!DeliveryLive || ball.WasHit)
        {
            return;
        }

        ShotKind shot = Bat != null ? Bat.LastShot : ShotKind.Drive;
        float align = 1f;
        if (BatterControl != null && BatterControl.Batter != null)
        {
            align = 1f - Mathf.Clamp01(Mathf.Abs(ball.transform.position.x - BatterControl.Batter.position.x) / 1.1f);
        }

        float contact = Mathf.Clamp01(quality * Mathf.Lerp(0.45f, 1f, align));
        ball.Strike(ShotVelocity(shot, contact));
        DeliveryLive = false;
        BallInPlay = true;
        hitTime = Time.time;
        LastOutcome = ShotOutcome(shot, contact);
        StatusText = LastOutcome;
        HelpText = "Fielders are chasing. C cycles the camera.";
    }

    public void NotifyStumpHit(CricketBall ball)
    {
        if (!DeliveryLive && !BallInPlay)
        {
            return;
        }

        FinishDelivery(ball.WasHit ? "Stumps after contact" : "Bowled");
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
        Bat.TrySwing(Mathf.Clamp01(quality), Bat.SwingSeconds, BatterControl.SelectedShot);
        StatusText = quality > 0.82f ? "Perfect swing" : quality > 0.45f ? "Playable swing" : "Early or late swing";
    }

    void TryAiShot()
    {
        if (Role != PlayRole.Bowling || aiSwung || Bat == null || Ball == null)
        {
            return;
        }

        if (Ball.transform.position.z < PitchDimensions.BatterCrease.z - 1.15f)
        {
            return;
        }

        aiSwung = true;
        float quality = 0.62f;
        ShotKind shot = Ball.transform.position.x > 0.18f ? ShotKind.Cut : Ball.transform.position.x < -0.18f ? ShotKind.Pull : ShotKind.Drive;
        Bat.TrySwing(quality, 0.26f, shot);
    }

    void TickFielding()
    {
        if (Fielders != null && !string.IsNullOrEmpty(Fielders.Status))
        {
            StatusText = Fielders.Status;
        }

        if (Time.time - hitTime > 14f)
        {
            FinishDelivery(Ball.WasHit ? "Runs" : LastOutcome);
        }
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
        ApplyScore(outcome);
        if (InningsOver)
        {
            StatusText = "Innings over  " + ScoreText;
            HelpText = "Harbor Kings finished on " + Runs + " for " + Wickets + ". Press R to play again.";
            return;
        }

        StatusText = outcome + "  —  Space to bowl again";
        HelpText = OutcomeHelp(outcome);
    }

    void ApplyScore(string outcome)
    {
        BallsBowled++;
        if (outcome == "Caught" || outcome == "Bowled")
        {
            Wickets++;
        }
        else if (outcome.Contains("Middled"))
        {
            Runs += outcome.Contains("drive") || outcome.Contains("pull") ? 6 : 4;
        }
        else if (outcome.Contains("Timed") || outcome == "Returned" || outcome == "Runs")
        {
            Runs += 1;
        }

        if (Wickets >= 10 || BallsBowled >= 30)
        {
            InningsOver = true;
        }
    }

    void ResetInnings()
    {
        Runs = 0;
        Wickets = 0;
        BallsBowled = 0;
        InningsOver = false;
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
    }

    string HelpForIdle()
    {
        if (Role == PlayRole.Bowling)
        {
            return "You are bowling. A/D sets line, W/S sets length. Space bowls. B switches back to batting. C cycles cameras.";
        }

        return "You are batting. A/D moves on the crease. 1 defend, 2 drive, 3 pull, 4 cut. Space bowls or plays the shot. B switches to bowling. C cycles cameras.";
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
                return "A fielder caught the ball. Press Space for the next ball.";
            case "Returned":
                return "A fielder returned the ball. Press Space for the next ball.";
            default:
                return "Press Space for the next ball. B switches batting and bowling. C cycles cameras.";
        }
    }

    static float ComputeTiming(float ballZ)
    {
        float start = -2f;
        float end = PitchDimensions.BatterCrease.z + 0.35f;
        return Mathf.InverseLerp(start, end, ballZ);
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

    static bool WasResetPressed()
    {
        Keyboard keyboard = Keyboard.current;
        return keyboard != null && keyboard.rKey.wasPressedThisFrame;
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
