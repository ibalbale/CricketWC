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
        // Preserve the exact approved V11 materials and glove colors; the
        // original recoloring path paints every material slot the same color.
        if (GetComponent<V11BatterMotion>() != null)
        {
            WriteNameplate();
            return;
        }
        // Keep authored material slots and separate equipment/skin details.
        // Do not multiply every material by the same synthetic color map.
        foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
        {
            foreach (Material material in renderer.materials)
            {
                if (material == null) continue;
                string n=material.name.ToLowerInvariant();
                Color tint = material.color;
                if (n.Contains("uniform") && n.Contains("gold")) tint=Secondary;
                else if (n.Contains("uniform") && n.Contains("navy")) tint=Color.Lerp(Primary, Color.black, .52f);
                else if (n.Contains("uniform")) tint=Primary;
                else if (n.Contains("skin") && !n.Contains("lip")) tint=Skin;
                else if (n.Contains("helmet shell")) tint=Helmet;
                material.color=tint;
                if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor",tint);
                if (material.HasProperty("_Smoothness") && n.Contains("uniform")) material.SetFloat("_Smoothness",.19f);
            }
        }
        WriteNameplate();
    }

    void ApplyMap(string meshName, Texture2D texture, Color color)
    {
        Renderer[] renderers = GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            if (renderers[i].name != meshName && renderers[i].gameObject.name != meshName)
            {
                continue;
            }

            Material[] materials = renderers[i].materials;
            for (int m = 0; m < materials.Length; m++)
            {
                materials[m].color = color;
                if (materials[m].HasProperty("_BaseMap"))
                {
                    materials[m].SetTexture("_BaseMap", texture);
                }

                if (materials[m].HasProperty("_MainTex"))
                {
                    materials[m].SetTexture("_MainTex", texture);
                }

                materials[m].SetColor("_BaseColor", color);
            }

            renderers[i].materials = materials;
        }
    }

    static Texture2D PaintKit(Color primary, Color secondary, string name, int number)
    {
        Texture2D texture = new Texture2D(256, 256, TextureFormat.RGBA32, false);
        for (int y = 0; y < 256; y++)
        {
            for (int x = 0; x < 256; x++)
            {
                Color pixel = primary;
                if (y > 210 || y < 18)
                {
                    pixel = secondary;
                }
                else if (x > 118 && x < 138)
                {
                    pixel = Color.Lerp(primary, secondary, 0.65f);
                }

                texture.SetPixel(x, y, pixel);
            }
        }

        DrawNumber(texture, number, secondary);
        texture.Apply();
        texture.name = "Kit_" + name + "_" + number;
        return texture;
    }

    static Texture2D PaintSkin(Color skin)
    {
        Texture2D texture = new Texture2D(128, 128, TextureFormat.RGBA32, false);
        for (int y = 0; y < 128; y++)
        {
            for (int x = 0; x < 128; x++)
            {
                float shade = 0.92f + Mathf.PerlinNoise(x * 0.07f, y * 0.07f) * 0.12f;
                texture.SetPixel(x, y, skin * shade);
            }
        }

        texture.Apply();
        return texture;
    }

    static void DrawNumber(Texture2D texture, int number, Color color)
    {
        if (number <= 0)
        {
            return;
        }

        string digits = number.ToString();
        int startX = 128 - digits.Length * 18;
        for (int d = 0; d < digits.Length; d++)
        {
            DrawDigit(texture, digits[d] - '0', startX + d * 36, 96, color);
        }
    }

    static void DrawDigit(Texture2D texture, int digit, int ox, int oy, Color color)
    {
        bool[] segs = DigitSegments(digit);
        if (segs[0]) Fill(texture, ox + 6, oy + 52, 22, 6, color);
        if (segs[1]) Fill(texture, ox + 26, oy + 30, 6, 22, color);
        if (segs[2]) Fill(texture, ox + 26, oy + 6, 6, 22, color);
        if (segs[3]) Fill(texture, ox + 6, oy + 4, 22, 6, color);
        if (segs[4]) Fill(texture, ox + 2, oy + 6, 6, 22, color);
        if (segs[5]) Fill(texture, ox + 2, oy + 30, 6, 22, color);
        if (segs[6]) Fill(texture, ox + 6, oy + 28, 22, 6, color);
    }

    static bool[] DigitSegments(int digit)
    {
        switch (digit)
        {
            case 0: return new[] { true, true, true, true, true, true, false };
            case 1: return new[] { false, true, true, false, false, false, false };
            case 2: return new[] { true, true, false, true, true, false, true };
            case 3: return new[] { true, true, true, true, false, false, true };
            case 4: return new[] { false, true, true, false, false, true, true };
            case 5: return new[] { true, false, true, true, false, true, true };
            case 6: return new[] { true, false, true, true, true, true, true };
            case 7: return new[] { true, true, true, false, false, false, false };
            case 8: return new[] { true, true, true, true, true, true, true };
            default: return new[] { true, true, true, true, false, true, true };
        }
    }

    static void Fill(Texture2D texture, int x, int y, int w, int h, Color color)
    {
        for (int py = y; py < y + h; py++)
        {
            for (int px = x; px < x + w; px++)
            {
                if (px >= 0 && py >= 0 && px < texture.width && py < texture.height)
                {
                    texture.SetPixel(px, py, color);
                }
            }
        }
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
        bool baked = GetComponent<V11BatterMotion>() != null;
        Transform plate = transform.Find("Nameplate");
        // The legacy nameplate now follows the chest bone. Find it again
        // when recycled actors receive the next batter's identity.
        if (plate == null)
        {
            foreach (TextMesh existing in GetComponentsInChildren<TextMesh>(true))
                if (existing.name == "Nameplate") { plate = existing.transform; break; }
        }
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
            if (!baked) AttachLegacyNameplate(plate);
        }

        if (baked)
        {
            // TextMesh's visible front is local -Z. The jersey label lives
            // at the model back (-Z), so a 180-degree rotation mirrored it.
            plate.localRotation = Quaternion.identity;
        }
        TextMesh label = plate.GetComponent<TextMesh>();
        if (label != null)
        {
            label.text = JerseyName + "  " + JerseyNumber;
            label.color = Secondary;
            if (!baked) label.characterSize = Mathf.Clamp(.27f / Mathf.Max(7, label.text.Length), .018f, .032f);
        }
    }

    void AttachLegacyNameplate(Transform plate)
    {
        Transform chest = null, foot = null, toes = null;
        foreach (Transform bone in GetComponentsInChildren<Transform>(true))
        {
            if (bone.name == "Chest") chest = bone;
            if (bone.name == "Foot.R") foot = bone;
            if (bone.name == "Toes.R") toes = bone;
        }
        Vector3 forward = transform.forward;
        if (foot != null && toes != null)
        {
            Vector3 actual = Vector3.ProjectOnPlane(toes.position - foot.position, Vector3.up);
            if (actual.sqrMagnitude > .00001f) forward = actual.normalized;
        }
        // TextMesh faces its negative Z. The plate belongs on the back,
        // not floating in front of the shirt or mirrored from the side.
        float scale = Mathf.Max(.0001f, Mathf.Abs(transform.lossyScale.y));
        Vector3 center = chest != null ? chest.position + Vector3.up * (.075f * scale) :
            transform.position + Vector3.up * (1.315f * scale);
        plate.SetPositionAndRotation(center - forward * (.135f * scale), Quaternion.LookRotation(forward, Vector3.up));
        if (chest != null) plate.SetParent(chest, true);
    }
}
