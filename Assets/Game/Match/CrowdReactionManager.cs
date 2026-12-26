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
        SetScreen("STRIKE PARK");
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
            label.transform.localPosition = Vector3.zero;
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

        // Both screens face the field. Do not render through the back of
        // a TextMesh, and compensate for the board's nonuniform scale.
        Transform labelTransform = mesh.transform;
        Vector3 inward = new Vector3(-board.transform.position.x, 0f, -board.transform.position.z).normalized;
        if (inward.sqrMagnitude < 0.01f) inward = Vector3.back;
        labelTransform.rotation = Quaternion.LookRotation(-inward, Vector3.up);
        Vector3 boardScale = board.transform.lossyScale;
        labelTransform.position = board.transform.position + inward * (Mathf.Abs(boardScale.z) * 0.5f + 0.06f);
        labelTransform.localScale = new Vector3(1f / Mathf.Max(0.001f, Mathf.Abs(boardScale.x)),
            1f / Mathf.Max(0.001f, Mathf.Abs(boardScale.y)), 1f / Mathf.Max(0.001f, Mathf.Abs(boardScale.z)));
        mesh.characterSize = 0.27f;
        mesh.color = Color.white;
        mesh.text = text;
    }
}
