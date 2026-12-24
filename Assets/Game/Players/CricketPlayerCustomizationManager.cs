using UnityEngine;

public class CricketPlayerCustomizationManager : MonoBehaviour
{
    public Color Primary = new Color(0.055f, 0.486f, 0.482f);
    public Color Secondary = new Color(0.831f, 0.627f, 0.09f);
    public Color Skin = new Color(0.72f, 0.52f, 0.38f);
    public Color Helmet = new Color(0.055f, 0.486f, 0.482f);
    public string JerseyName = "VENN";
    public int JerseyNumber = 1;

    public void Apply(Color primary, Color secondary, Color skin, string jerseyName, int number)
    {
        Primary = primary;
        Secondary = secondary;
        Skin = skin;
        Helmet = primary;
        JerseyName = jerseyName;
        JerseyNumber = number;
        Tint("Player_Uniform", Primary);
        Tint("Player_Uniform_Mobile", Primary);
        Tint("Player_Skin", Skin);
        Tint("Player_Skin_Mobile", Skin);
        Tint("Equipment_Helmet", Helmet);
        Tint("Equipment_Helmet_Mobile", Helmet);
        Tint("Equipment_Pads", Color.white);
        Tint("Equipment_Pads_Mobile", Color.white);
        WriteNameplate();
    }

    void Tint(string meshName, Color color)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].name != meshName && renderers[i].gameObject.name != meshName)
            {
                continue;
            }

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            renderers[i].GetPropertyBlock(block);
            block.SetColor("_BaseColor", color);
            block.SetColor("_Color", color);
            renderers[i].SetPropertyBlock(block);
        }
    }

    void WriteNameplate()
    {
        Transform plate = transform.Find("Nameplate");
        if (plate == null)
        {
            GameObject go = new GameObject("Nameplate");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.28f, -0.16f);
            go.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            TextMesh mesh = go.AddComponent<TextMesh>();
            mesh.fontSize = 32;
            mesh.characterSize = 0.04f;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.color = Secondary;
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                mesh.font = font;
            }

            plate = go.transform;
        }

        TextMesh label = plate.GetComponent<TextMesh>();
        if (label != null)
        {
            label.text = JerseyName + "  " + JerseyNumber;
            label.color = Secondary;
        }
    }
}
