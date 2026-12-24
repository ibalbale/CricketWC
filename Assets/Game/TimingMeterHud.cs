using UnityEngine;

public class TimingMeterHud : MonoBehaviour
{
    public BallPrototypeDirector Director;
    public Transform Ball;
    public Transform Batter;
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
        DrawWorldLabel(Ball, "Ball", new Color(1f, 0.92f, 0.35f));
        DrawWorldLabel(Batter, "Batter", Color.white);
        DrawWorldLabel(Stumps, "Stumps", new Color(1f, 0.86f, 0.45f));

        GUI.Box(new Rect(16f, 16f, 560f, 118f), GUIContent.none);
        GUI.Label(new Rect(28f, 24f, 536f, 28f), "You are batting", titleStyle);
        GUI.Label(new Rect(28f, 54f, 536f, 70f), Director.HelpText, bodyStyle);

        const float width = 460f;
        const float height = 26f;
        float x = (Screen.width - width) * 0.5f;
        float y = Screen.height - 86f;

        GUI.Box(new Rect(x - 10f, y - 40f, width + 20f, 118f), GUIContent.none);
        GUI.Label(new Rect(x, y - 34f, width, 26f), "Press Space when the white marker is in the yellow", bodyStyle);

        DrawRect(new Rect(x, y, width, height), new Color(0.12f, 0.12f, 0.12f, 0.92f));
        DrawRect(new Rect(x + width * 0.40f, y, width * 0.20f, height), new Color(0.2f, 0.7f, 0.28f, 0.95f));
        DrawRect(new Rect(x + width * 0.46f, y, width * 0.08f, height), new Color(0.95f, 0.85f, 0.2f, 0.95f));

        float marker = Mathf.Clamp01(Director.Timing01);
        DrawRect(new Rect(x + marker * width - 2f, y - 5f, 5f, height + 10f), Color.white);

        GUI.Label(new Rect(x, y + 32f, width, 28f), Director.StatusText, titleStyle);
    }

    void DrawWorldLabel(Transform target, string text, Color color)
    {
        Camera camera = Camera.main;
        if (camera == null || target == null)
        {
            return;
        }

        Vector3 screen = camera.WorldToScreenPoint(target.position + Vector3.up * 1.15f);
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
