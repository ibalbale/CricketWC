using UnityEngine;

public static class KingswaterStadium
{
    public static void Build(Material grass, Material stone, Material seat, Material rope, Material screen, Material water)
    {
        CreateRope(rope);
        CreateStands(seat, stone);
        CreatePavilion(stone);
        CreateScreens(screen);
        CreateLights(stone);
        CreateSkyline(stone, water);
        CreateHoardings();
        CreateCrowd();
        _ = grass;
    }

    static void CreateRope(Material rope)
    {
        int segments = 48;
        float radius = 68f;
        for (int i = 0; i < segments; i++)
        {
            float angle = i * Mathf.PI * 2f / segments;
            GameObject bit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bit.name = "BoundaryRope";
            bit.transform.position = new Vector3(Mathf.Cos(angle) * radius, 0.08f, Mathf.Sin(angle) * radius);
            bit.transform.rotation = Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, 90f);
            bit.transform.localScale = new Vector3(0.08f, radius * Mathf.PI / segments, 0.08f);
            bit.GetComponent<Renderer>().sharedMaterial = rope;
            DestroyCollider(bit);
        }
    }

    static void CreateStands(Material seat, Material stone)
    {
        int bays = 16;
        for (int i = 0; i < bays; i++)
        {
            float angle = i * Mathf.PI * 2f / bays;
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            GameObject stand = GameObject.CreatePrimitive(PrimitiveType.Cube);
            stand.name = "Stand" + i;
            stand.transform.position = outward * 78f + Vector3.up * 3.2f;
            stand.transform.rotation = Quaternion.LookRotation(outward);
            stand.transform.localScale = new Vector3(22f, 6.4f, 10f);
            stand.GetComponent<Renderer>().sharedMaterial = i % 2 == 0 ? seat : stone;
            DestroyCollider(stand);

            GameObject roof = GameObject.CreatePrimitive(PrimitiveType.Cube);
            roof.name = "Roof" + i;
            roof.transform.position = outward * 80f + Vector3.up * 7.1f;
            roof.transform.rotation = Quaternion.LookRotation(outward);
            roof.transform.localScale = new Vector3(23f, 0.35f, 11f);
            roof.GetComponent<Renderer>().sharedMaterial = stone;
            DestroyCollider(roof);
        }
    }

    static void CreatePavilion(Material stone)
    {
        GameObject pavilion = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pavilion.name = "Pavilion";
        pavilion.transform.position = new Vector3(0f, 5f, -86f);
        pavilion.transform.localScale = new Vector3(28f, 10f, 10f);
        pavilion.GetComponent<Renderer>().sharedMaterial = stone;
        DestroyCollider(pavilion);
        Label(pavilion.transform, "Kingswater Oval", new Vector3(0f, 0.62f, 0.52f), 0.18f);
    }

    static void CreateScreens(Material screen)
    {
        CreateScreen("SightScreenFar", new Vector3(0f, 4.5f, 74f), screen);
        CreateScreen("SightScreenNear", new Vector3(0f, 4.5f, -74f), screen);
    }

    static void CreateScreen(string name, Vector3 position, Material screen)
    {
        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = name;
        board.transform.position = position;
        board.transform.localScale = new Vector3(10f, 9f, 0.4f);
        board.GetComponent<Renderer>().sharedMaterial = screen;
        DestroyCollider(board);
    }

    static void CreateLights(Material stone)
    {
        Vector3[] spots =
        {
            new Vector3(62f, 0f, 62f),
            new Vector3(-62f, 0f, 62f),
            new Vector3(62f, 0f, -62f),
            new Vector3(-62f, 0f, -62f)
        };

        for (int i = 0; i < spots.Length; i++)
        {
            GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pole.name = "Floodlight" + i;
            pole.transform.position = spots[i] + Vector3.up * 11f;
            pole.transform.localScale = new Vector3(0.7f, 11f, 0.7f);
            pole.GetComponent<Renderer>().sharedMaterial = stone;
            DestroyCollider(pole);

            GameObject lamp = GameObject.CreatePrimitive(PrimitiveType.Cube);
            lamp.name = "Lamp" + i;
            lamp.transform.position = spots[i] + Vector3.up * 22.2f;
            lamp.transform.localScale = new Vector3(4.2f, 1.1f, 1.4f);
            lamp.GetComponent<Renderer>().sharedMaterial = stone;
            DestroyCollider(lamp);
        }
    }

    static void CreateSkyline(Material stone, Material water)
    {
        GameObject harbor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        harbor.name = "Harbor";
        harbor.transform.position = new Vector3(0f, -0.4f, 118f);
        harbor.transform.localScale = new Vector3(180f, 0.4f, 40f);
        harbor.GetComponent<Renderer>().sharedMaterial = water;
        DestroyCollider(harbor);

        for (int i = 0; i < 9; i++)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Skyline" + i;
            float x = -48f + i * 12f;
            float height = 8f + (i % 4) * 3.5f;
            block.transform.position = new Vector3(x, height * 0.5f, 108f);
            block.transform.localScale = new Vector3(8f, height, 8f);
            block.GetComponent<Renderer>().sharedMaterial = stone;
            DestroyCollider(block);
        }
    }

    static void CreateHoardings()
    {
        string[] brands =
        {
            "Tide and Timber",
            "Northline Optics",
            "Kestrel Mutual",
            "Brine and Co",
            "Highwire Transit",
            "Lantern Mill"
        };
        Color[] colors =
        {
            new Color(0.05f, 0.38f, 0.4f),
            new Color(0.12f, 0.18f, 0.32f),
            new Color(0.42f, 0.16f, 0.18f),
            new Color(0.18f, 0.32f, 0.22f),
            new Color(0.28f, 0.22f, 0.12f),
            new Color(0.2f, 0.2f, 0.24f)
        };

        for (int i = 0; i < 18; i++)
        {
            float angle = i * Mathf.PI * 2f / 18f + 0.1f;
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
            board.name = "Hoarding" + i;
            board.transform.position = outward * 70.5f + Vector3.up * 0.7f;
            board.transform.rotation = Quaternion.LookRotation(-outward);
            board.transform.localScale = new Vector3(8.5f, 1.3f, 0.2f);
            board.GetComponent<Renderer>().sharedMaterial = Make(colors[i % colors.Length]);
            DestroyCollider(board);
            Label(board.transform, brands[i % brands.Length], new Vector3(0f, 0f, -0.6f), 0.12f);
        }
    }

    static void CreateCrowd()
    {
        GameObject root = new GameObject("Crowd");
        CrowdBob bob = root.AddComponent<CrowdBob>();
        int count = 0;
        for (int bay = 0; bay < 16; bay++)
        {
            float angle = bay * Mathf.PI * 2f / 16f;
            Vector3 outward = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            Vector3 side = new Vector3(-outward.z, 0f, outward.x);
            for (int row = 0; row < 4; row++)
            {
                for (int seat = 0; seat < 8; seat++)
                {
                    GameObject person = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    person.name = "Spectator";
                    person.transform.SetParent(root.transform, false);
                    person.transform.position = outward * (74.5f + row * 1.3f) + side * (-7f + seat * 2f) + Vector3.up * (1.5f + row * 0.85f);
                    person.transform.localScale = new Vector3(0.38f, 0.42f, 0.38f);
                    Color shirt = Color.HSVToRGB((bay * 0.07f + seat * 0.03f) % 1f, 0.45f, 0.75f);
                    person.GetComponent<Renderer>().sharedMaterial = Make(shirt);
                    DestroyCollider(person);
                    count++;
                }
            }
        }

        bob.Capture();
        _ = count;
    }

    static void Label(Transform parent, string text, Vector3 localPosition, float size)
    {
        GameObject label = new GameObject("Label");
        label.transform.SetParent(parent, false);
        label.transform.localPosition = localPosition;
        TextMesh mesh = label.AddComponent<TextMesh>();
        mesh.text = text;
        mesh.fontSize = 48;
        mesh.characterSize = size;
        mesh.anchor = TextAnchor.MiddleCenter;
        mesh.alignment = TextAlignment.Center;
        mesh.color = Color.white;
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font != null)
        {
            mesh.font = font;
        }
    }

    static void DestroyCollider(GameObject target)
    {
        Collider collider = target.GetComponent<Collider>();
        if (collider != null)
        {
            Object.DestroyImmediate(collider);
        }
    }

    static Material Make(Color color)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.color = color;
        return material;
    }
}
