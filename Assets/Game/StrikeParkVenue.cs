using System.Globalization;
using System.IO;
using UnityEngine;

public static class StrikeParkVenue
{
    public const float BoundaryRadiusX = 70f;
    public const float BoundaryRadiusZ = 65f;

    public static bool Build()
    {
        GameObject prefab = LoadVenue();
        if (prefab == null)
        {
            return false;
        }

        GameObject venue = Object.Instantiate(prefab);
        venue.name = "StrikePark";
        venue.transform.position = Vector3.zero;
        venue.transform.rotation = Quaternion.identity;
        venue.transform.localScale = Vector3.one;
        ConvertMaterials(venue);
        MarkStatic(venue);
        EnsureNamedMarker("Pavilion", new Vector3(0f, 2f, -78f));
        EnsureNamedMarker("BoundaryRope", new Vector3(0f, 0.08f, BoundaryRadiusZ));
        EnsureScoreScreens(venue);
        AddFloodlights();
        BuildCrowd();
        return true;
    }

    public static void HideStaticWickets()
    {
        GameObject venue = GameObject.Find("StrikePark");
        if (venue == null) return;
        foreach (Renderer r in venue.GetComponentsInChildren<Renderer>(true))
            if (r.name.Contains("Stump_") || r.name.Contains("Bail_")) r.enabled = false;
    }

    static GameObject LoadVenue()
    {
        GameObject resource = Resources.Load<GameObject>(Application.isMobilePlatform ? "CricketVenue_Mobile" : "CricketVenue_Complete");
        if (resource != null)
        {
            return resource;
        }

#if UNITY_EDITOR
        string path = Application.isMobilePlatform
            ? "Assets/Cricket/Environment/CricketVenue_Mobile.fbx"
            : "Assets/Cricket/Environment/CricketVenue_Complete.fbx";
        return UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
#else
        return null;
#endif
    }

    static void ConvertMaterials(GameObject venue)
    {
        Shader lit = Shader.Find("Universal Render Pipeline/Lit");
        if (lit == null)
        {
            return;
        }

        Renderer[] renderers = venue.GetComponentsInChildren<Renderer>(true);
        for (int i = 0; i < renderers.Length; i++)
        {
            Material[] materials = renderers[i].materials;
            for (int m = 0; m < materials.Length; m++)
            {
                if (materials[m] == null)
                {
                    continue;
                }

                Texture texture = materials[m].mainTexture;
                Color color = materials[m].color;
                materials[m].shader = lit;
                materials[m].color = color;
                if (texture != null)
                {
                    materials[m].SetTexture("_BaseMap", texture);
                    materials[m].mainTexture = texture;
                }
            }

            renderers[i].materials = materials;
        }
    }

    static void MarkStatic(GameObject venue)
    {
        Transform[] children = venue.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            children[i].gameObject.isStatic = true;
        }
    }

    static void EnsureNamedMarker(string name, Vector3 position)
    {
        if (GameObject.Find(name) != null)
        {
            return;
        }

        GameObject marker = new GameObject(name);
        marker.transform.position = position;
    }

    static void EnsureScoreScreens(GameObject venue)
    {
        if (GameObject.Find("SightScreenFar") == null)
        {
            CreateScreen("SightScreenFar", new Vector3(0f, 6.5f, 72f));
        }

        if (GameObject.Find("SightScreenNear") == null)
        {
            CreateScreen("SightScreenNear", new Vector3(0f, 6.5f, -72f));
        }

        _ = venue;
    }

    static void CreateScreen(string name, Vector3 position)
    {
        GameObject board = GameObject.CreatePrimitive(PrimitiveType.Cube);
        board.name = name;
        board.transform.position = position;
        board.transform.localScale = new Vector3(10f, 4.5f, 0.3f);
        board.GetComponent<Renderer>().sharedMaterial.color = new Color(0.08f, 0.1f, 0.12f);
        Object.Destroy(board.GetComponent<Collider>());
    }

    static void AddFloodlights()
    {
        Vector3[] spots =
        {
            new Vector3(62f, 28f, 62f),
            new Vector3(-62f, 28f, 62f),
            new Vector3(62f, 28f, -62f),
            new Vector3(-62f, 28f, -62f)
        };

        for (int i = 0; i < spots.Length; i++)
        {
            GameObject lamp = new GameObject("FloodlightLamp" + i);
            lamp.transform.position = spots[i];
            lamp.transform.LookAt(Vector3.zero);
            Light light = lamp.AddComponent<Light>();
            light.type = LightType.Spot;
            light.range = 140f;
            light.spotAngle = 78f;
            light.intensity = 2.4f;
            light.color = new Color(1f, 0.96f, 0.88f);
        }
    }

    static void BuildCrowd()
    {
        GameObject root = new GameObject("Crowd");
        CrowdBob bob = root.AddComponent<CrowdBob>();
        string path = Path.Combine(Application.dataPath, "Cricket", "Environment", "Unity", "CrowdSeatAnchors.csv");
        if (!File.Exists(path))
        {
            path = Path.Combine(Application.dataPath, "Content", "Misc", "CricketEnvironment", "Unity", "CrowdSeatAnchors.csv");
        }

        int placed = 0;
        if (File.Exists(path))
        {
            string[] lines = File.ReadAllLines(path);
            for (int i = 1; i < lines.Length; i += 18)
            {
                string[] parts = lines[i].Split(',');
                if (parts.Length < 8)
                {
                    continue;
                }

                float x = float.Parse(parts[4], CultureInfo.InvariantCulture);
                float y = float.Parse(parts[5], CultureInfo.InvariantCulture);
                float z = float.Parse(parts[6], CultureInfo.InvariantCulture);
                float yaw = float.Parse(parts[7], CultureInfo.InvariantCulture);
                SpawnSpectator(root.transform, new Vector3(x, y, z), yaw, placed);
                placed++;
            }
        }

        if (placed == 0)
        {
            for (int i = 0; i < 64; i++)
            {
                float angle = i * Mathf.PI * 2f / 64f;
                SpawnSpectator(root.transform, new Vector3(Mathf.Cos(angle) * 78f, 2.2f, Mathf.Sin(angle) * 74f), -angle * Mathf.Rad2Deg, i);
            }
        }

        bob.Capture();
    }

    static void SpawnSpectator(Transform parent, Vector3 position, float yaw, int index)
    {
        GameObject person = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        person.name = "Spectator";
        person.transform.SetParent(parent, false);
        person.transform.position = position + Vector3.up * 0.42f;
        person.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        person.transform.localScale = new Vector3(0.34f, 0.4f, 0.34f);
        Color shirt = Color.HSVToRGB((index * 0.07f) % 1f, 0.42f, 0.78f);
        person.GetComponent<Renderer>().sharedMaterial.color = shirt;
        Object.Destroy(person.GetComponent<Collider>());
    }
}
