using UnityEngine;
using UnityEngine.InputSystem;

public class BallPrototypeDirector : MonoBehaviour
{
    public CricketBall Ball;
    public BatSwing Bat;
    public StumpWicket Wicket;
    public TimingMeterHud Hud;

    public float Timing01 { get; private set; }
    public string StatusText { get; private set; } = "Press Space to bowl";
    public string HelpText { get; private set; } = "The ball comes from the far end toward the batter. Watch it bounce, then swing.";
    public string LastOutcome { get; private set; } = "";
    public bool DeliveryLive { get; private set; }
    public bool WaitingForNextBall { get; private set; }

    float deliveryStart;
    bool swingConsumed;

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
        StatusText = "Press Space to bowl";
        HelpText = "The ball comes from the far end toward the batter. Watch it bounce, then swing.";
        Ball.ResetBall(PitchDimensions.BowlerRelease);
    }

    void Update()
    {
        if (WasResetPressed())
        {
            BowlNext();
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

        if (!DeliveryLive || Ball == null)
        {
            return;
        }

        Timing01 = ComputeTiming(Ball.transform.position.z);
        if (!swingConsumed && WasPlayPressed())
        {
            swingConsumed = true;
            float quality = 1f - Mathf.Abs(Timing01 - 0.5f) * 2f;
            Bat.TrySwing(Mathf.Clamp01(quality));
            StatusText = quality > 0.82f ? "Perfect swing" : quality > 0.45f ? "Playable swing" : "Early or late swing";
        }

        if (Ball.transform.position.z > PitchDimensions.HalfLength + 1.6f || Ball.transform.position.y < -1f)
        {
            FinishDelivery(Ball.WasHit ? "Runs" : "Beaten");
        }
        else if (Time.time - deliveryStart > 6f)
        {
            FinishDelivery(Ball.WasHit ? "Runs" : "Dead ball");
        }
    }

    public void BowlNext()
    {
        LastOutcome = "";
        WaitingForNextBall = false;
        DeliveryLive = true;
        swingConsumed = false;
        Timing01 = 0f;
        deliveryStart = Time.time;
        StatusText = "Ball on its way";
        HelpText = "Watch the ball. Swing when the white marker reaches the yellow.";

        if (Wicket != null)
        {
            Wicket.ResetWicket();
        }

        Ball.ResetBall(PitchDimensions.BowlerRelease);
        Vector3 target = new Vector3(0.02f, PitchDimensions.BallRadius, 1.4f);
        Vector3 toTarget = target - PitchDimensions.BowlerRelease;
        float speed = 20.5f;
        Vector3 velocity = toTarget.normalized * speed;
        velocity.y = -1.8f;
        Ball.Bowl(velocity, new Vector3(18f, 2f, 0f));
    }

    public void NotifyBatContact(CricketBall ball, float quality)
    {
        if (!DeliveryLive || ball.WasHit)
        {
            return;
        }

        float power = Mathf.Lerp(8f, 28f, quality);
        Vector3 shot = new Vector3(Mathf.Lerp(-6f, 4f, quality), Mathf.Lerp(2.5f, 7.5f, quality), -power);
        ball.Strike(shot);
        FinishDelivery(quality > 0.82f ? "Middled" : quality > 0.45f ? "Timed shot" : "Edge");
    }

    public void NotifyStumpHit(CricketBall ball)
    {
        if (!DeliveryLive)
        {
            return;
        }

        FinishDelivery(ball.WasHit ? "Stumps after contact" : "Bowled");
    }

    void FinishDelivery(string outcome)
    {
        if (!DeliveryLive)
        {
            return;
        }

        DeliveryLive = false;
        WaitingForNextBall = true;
        LastOutcome = outcome;
        StatusText = outcome + "  —  Space to bowl again";
        HelpText = OutcomeHelp(outcome);
    }

    static string OutcomeHelp(string outcome)
    {
        switch (outcome)
        {
            case "Bowled":
                return "The ball hit the stumps. That is out. Press Space for the next ball.";
            case "Beaten":
                return "The ball beat the bat and missed the stumps. Press Space for the next ball.";
            case "Middled":
                return "Clean hit. The timing was in the yellow. Press Space for the next ball.";
            case "Timed shot":
                return "You hit the ball. Press Space for the next ball.";
            case "Edge":
                return "Late or early contact. The ball clipped the bat. Press Space for the next ball.";
            default:
                return "Press Space for the next ball.";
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
}
