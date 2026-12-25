using UnityEngine;

public class TimingMeterHud : MonoBehaviour
{
    public BallPrototypeDirector Director;
    public Transform Ball;
    public Transform Batter;
    public Transform Bat;
    public Transform Stumps;

    Texture2D white;
    GUIStyle titleStyle;
    GUIStyle bodyStyle;
    GUIStyle worldStyle;

    void Awake()
    {
        white = Texture2D.whiteTexture;
    }

    void OnGUI()
    {
        if (Director == null)
        {
            return;
        }

        EnsureStyles();
        bool live = Director.DeliveryLive || Director.BallInPlay;
        if (live)
        {
            DrawBallMarker();
            DrawWorldLabel(Ball, "Ball", new Color(1f, 0.95f, 0.2f), 0.22f);
        }
        if (Director.DeliveryLive && Director.Timing01 >= 0.42f && Director.Timing01 <= 0.62f)
        {
            GUI.Label(new Rect((Screen.width - 280f) * 0.5f, Screen.height * 0.38f, 280f, 36f), "STRIKE NOW", titleStyle);
        }

        float panelWidth = Mathf.Min(720f, Screen.width - 32f);
        GUI.Box(new Rect(16f, 16f, panelWidth, 188f), GUIContent.none);
        string role = Director.Role == PlayRole.Bowling ? "You are bowling" : "You are batting";
        string camera = Director.Cameras != null ? Director.Cameras.Mode.ToString() : "Broadcast";
        string shot = Director.ShotDirection != null ? Director.ShotDirection.Direction + " / " + Director.ShotDirection.Intent : "StraightDrive";
        GUI.Label(new Rect(28f, 22f, panelWidth - 24f, 24f), "STRIKE PARK   Harbor Kings vs Ridge Falcons", titleStyle);
        GUI.Label(new Rect(28f, 46f, panelWidth - 24f, 24f), Director.ScoreText + "   " + role + "   " + Director.DeliveryText + "   Camera: " + camera + "   Shot: " + shot, bodyStyle);
        GUI.Label(new Rect(28f, 70f, panelWidth - 24f, 40f), Director.HelpText, bodyStyle);
        string history = Director.Scoreboard != null ? Director.Scoreboard.HistoryText : "";
        string fow = Director.Scoreboard != null ? Director.Scoreboard.FallOfWickets : "";
        GUI.Label(new Rect(28f, 112f, panelWidth - 24f, 22f), "This over: " + history, bodyStyle);
        GUI.Label(new Rect(28f, 134f, panelWidth - 24f, 22f), string.IsNullOrEmpty(fow) ? "Fall of wickets: none" : "Fall of wickets: " + fow, bodyStyle);
        GUI.Label(new Rect(28f, 156f, panelWidth - 24f, 22f), Director.Audio != null ? Director.Audio.LastCommentary : "", bodyStyle);
        DeviceProfilerHud profiler = GetComponent<DeviceProfilerHud>();
        if (profiler != null)
        {
            GUI.Label(new Rect(Screen.width - 250f, 16f, 230f, 44f), profiler.Summary, bodyStyle);
        }
        string banner = Director.Scoreboard != null ? Director.Scoreboard.BannerNow : "";
        if (!string.IsNullOrEmpty(banner))
        {
            GUI.Label(new Rect((Screen.width - 420f) * 0.5f, Screen.height * 0.22f, 420f, 64f), banner, titleStyle);
        }

        const float width = 460f;
        const float height = 26f;
        float x = (Screen.width - width) * 0.5f;
        float y = Screen.height - 86f;

        GUI.Box(new Rect(x - 10f, y - 40f, width + 20f, 118f), GUIContent.none);
        if (Director.DeliveryLive && Director.Role == PlayRole.Batting)
        {
        GUI.Label(new Rect(x, y - 34f, width, 26f), "Press Space as the timing marker reaches green.", bodyStyle);

        DrawRect(new Rect(x, y, width, height), new Color(0.12f, 0.12f, 0.12f, 0.92f));
        DrawRect(new Rect(x + width * 0.40f, y, width * 0.20f, height), new Color(0.2f, 0.7f, 0.28f, 0.95f));
        DrawRect(new Rect(x + width * 0.46f, y, width * 0.08f, height), new Color(0.95f, 0.85f, 0.2f, 0.95f));

        float marker = Mathf.Clamp01(Director.Timing01);
        DrawRect(new Rect(x + marker * width - 2f, y - 5f, 5f, height + 10f), Color.white);
        }
        else GUI.Label(new Rect(x, y - 34f, width, 26f), "A/D move • Hold left/right to aim • Space to play", bodyStyle);

        GUI.Label(new Rect(x, y + 32f, width, 28f), Director.StatusText, titleStyle);
    }

    void DrawBallMarker()
    {
        Camera camera = Camera.main;
        if (camera == null || Ball == null)
        {
            return;
        }

        Vector3 screen = camera.WorldToScreenPoint(Ball.position);
        if (screen.z < 0.2f)
        {
            return;
        }

        float size = Mathf.Clamp(220f / screen.z, 18f, 42f);
        float x = screen.x - size * 0.5f;
        float y = Screen.height - screen.y - size * 0.5f;
        DrawRect(new Rect(x, y, size, 3f), new Color(1f, 0.95f, 0.15f, 0.95f));
        DrawRect(new Rect(x, y + size - 3f, size, 3f), new Color(1f, 0.95f, 0.15f, 0.95f));
        DrawRect(new Rect(x, y, 3f, size), new Color(1f, 0.95f, 0.15f, 0.95f));
        DrawRect(new Rect(x + size - 3f, y, 3f, size), new Color(1f, 0.95f, 0.15f, 0.95f));
    }

    void DrawWorldLabel(Transform target, string text, Color color, float height)
    {
        Camera camera = Camera.main;
        if (camera == null || target == null)
        {
            return;
        }

        Vector3 screen = camera.WorldToScreenPoint(target.position + Vector3.up * height);
        if (screen.z < 0.2f)
        {
            return;
        }

        Color previous = GUI.color;
        GUI.color = color;
        GUI.Label(new Rect(screen.x - 40f, Screen.height - screen.y - 28f, 90f, 24f), text, worldStyle);
        GUI.color = previous;
    }

    void EnsureStyles()
    {
        if (titleStyle != null)
        {
            return;
        }

        titleStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold
        };
        bodyStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 15,
            wordWrap = true
        };
        worldStyle = new GUIStyle(GUI.skin.label)
        {
            fontSize = 16,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleCenter
        };
    }

    void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, white);
        GUI.color = previous;
    }
}
