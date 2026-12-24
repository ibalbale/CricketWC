using UnityEngine;

public class TimingMeterHud : MonoBehaviour
{
    public BallPrototypeDirector Director;

    Texture2D white;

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

        const float width = 420f;
        const float height = 22f;
        float x = (Screen.width - width) * 0.5f;
        float y = Screen.height - 78f;

        GUI.Box(new Rect(x - 8f, y - 36f, width + 16f, 108f), GUIContent.none);
        GUI.Label(new Rect(x, y - 32f, width, 24f), "Space / click / A to play the shot");

        DrawRect(new Rect(x, y, width, height), new Color(0.12f, 0.12f, 0.12f, 0.9f));
        DrawRect(new Rect(x + width * 0.42f, y, width * 0.16f, height), new Color(0.2f, 0.7f, 0.28f, 0.95f));
        DrawRect(new Rect(x + width * 0.47f, y, width * 0.06f, height), new Color(0.95f, 0.85f, 0.2f, 0.95f));

        float marker = Mathf.Clamp01(Director.Timing01);
        DrawRect(new Rect(x + marker * width - 2f, y - 4f, 4f, height + 8f), Color.white);

        GUI.Label(new Rect(x, y + 28f, width, 24f), Director.StatusText);
        GUI.Label(new Rect(16f, 16f, 520f, 48f), "Greybox pitch  |  Broadcast camera  |  R to bowl again");
    }

    void DrawRect(Rect rect, Color color)
    {
        Color previous = GUI.color;
        GUI.color = color;
        GUI.DrawTexture(rect, white);
        GUI.color = previous;
    }
}
