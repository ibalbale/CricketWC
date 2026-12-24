using UnityEngine;

public class CrowdReactionManager : MonoBehaviour
{
    public CrowdBob Crowd;
    public AudioManager Audio;
    public string ScreenText { get; private set; } = "";

    float reactUntil;
    string mode = "ambient";

    public void ReactFour()
    {
        mode = "four";
        reactUntil = Time.time + 2.6f;
        ScreenText = "FOUR";
        SetScreen("FOUR");
        if (Crowd != null)
        {
            Crowd.SetReaction(CrowdMood.Cheer);
        }

        if (Audio != null)
        {
            Audio.PlayBoundary(false);
        }
    }

    public void ReactSix()
    {
        mode = "six";
        reactUntil = Time.time + 3.4f;
        ScreenText = "SIX";
        SetScreen("SIX");
        if (Crowd != null)
        {
            Crowd.SetReaction(CrowdMood.Jump);
        }

        if (Audio != null)
        {
            Audio.PlayBoundary(true);
        }
    }

    public void ReactWicket()
    {
        mode = "wicket";
        reactUntil = Time.time + 3.6f;
        ScreenText = "WICKET";
        SetScreen("WICKET");
        if (Crowd != null)
        {
            Crowd.SetReaction(CrowdMood.Roar);
        }

        if (Audio != null)
        {
            Audio.PlayWicket();
        }
    }

    public void Ambient()
    {
        mode = "ambient";
        ScreenText = "";
        SetScreen("Kingswater Oval");
        if (Crowd != null)
        {
            Crowd.SetReaction(CrowdMood.Ambient);
        }

        if (Audio != null)
        {
            Audio.SetCrowdIntensity(0.12f);
        }
    }

    void Update()
    {
        if (mode != "ambient" && Time.time > reactUntil)
        {
            Ambient();
        }
    }

    static void SetScreen(string text)
    {
        SetOne("SightScreenFar", text);
        SetOne("SightScreenNear", text);
    }

    static void SetOne(string name, string text)
    {
        GameObject board = GameObject.Find(name);
        if (board == null)
        {
            return;
        }

        TextMesh mesh = board.GetComponentInChildren<TextMesh>();
        if (mesh == null)
        {
            GameObject label = new GameObject("ScreenText");
            label.transform.SetParent(board.transform, false);
            label.transform.localPosition = new Vector3(0f, 0f, -0.6f);
            mesh = label.AddComponent<TextMesh>();
            mesh.fontSize = 64;
            mesh.characterSize = 0.12f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = Color.black;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                mesh.font = font;
            }
        }

        mesh.text = text;
    }
}
