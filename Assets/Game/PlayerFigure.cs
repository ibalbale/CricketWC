using UnityEngine;

public class PlayerFigure : MonoBehaviour
{
    public Transform Body;
    public bool Helmet = true;

    Vector3 restLocalPosition;
    Quaternion restLocalRotation;
    float stride;
    bool diving;
    float diveUntil;

    public static PlayerFigure Attach(Transform root, Color shirt, Color trousers, Color skin, Color helmet, bool withHelmet, bool pads)
    {
        GameObject figure = new GameObject("Figure");
        figure.transform.SetParent(root, false);
        figure.transform.localPosition = new Vector3(0f, root.position.y > 0.4f ? -0.9f : 0f, 0f);
        PlayerFigure player = figure.AddComponent<PlayerFigure>();
        player.Helmet = withHelmet;
        player.Build(shirt, trousers, skin, helmet, pads);
        return player;
    }

    public void SetMoving(bool moving)
    {
        if (diving)
        {
            return;
        }

        stride += Time.deltaTime * (moving ? 10f : 2.2f);
        float bob = moving ? Mathf.Abs(Mathf.Sin(stride)) * 0.05f : Mathf.Sin(stride) * 0.012f;
        transform.localPosition = restLocalPosition + Vector3.up * bob;
        if (Body != null)
        {
            Body.localRotation = Quaternion.Euler(moving ? 8f : 0f, 0f, moving ? Mathf.Sin(stride) * 6f : 0f);
        }
    }

    public void BeginDive(Vector3 worldTarget)
    {
        diving = true;
        diveUntil = Time.time + 0.62f;
        Vector3 look = worldTarget - transform.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
        {
            transform.rotation = Quaternion.LookRotation(look);
        }
    }

    public bool IsDiving => diving;

    void Awake()
    {
        restLocalPosition = transform.localPosition;
        restLocalRotation = transform.localRotation;
    }

    void LateUpdate()
    {
        if (!diving)
        {
            return;
        }

        float t = 1f - Mathf.Clamp01((diveUntil - Time.time) / 0.62f);
        float pitch = t < 0.45f ? Mathf.Lerp(0f, 78f, t / 0.45f) : Mathf.Lerp(78f, 0f, (t - 0.45f) / 0.55f);
        transform.localRotation = restLocalRotation * Quaternion.Euler(pitch, 0f, 0f);
        transform.localPosition = restLocalPosition + Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.18f;
        if (Time.time >= diveUntil)
        {
            diving = false;
            transform.localRotation = restLocalRotation;
            transform.localPosition = restLocalPosition;
        }
    }

    void Build(Color shirt, Color trousers, Color skin, Color helmet, bool pads)
    {
        Body = new GameObject("Body").transform;
        Body.SetParent(transform, false);

        Material shirtMat = Make(shirt);
        Material trouserMat = Make(trousers);
        Material skinMat = Make(skin);
        Material helmetMat = Make(helmet);
        Material padMat = Make(new Color(0.93f, 0.9f, 0.82f));
        Material shoeMat = Make(new Color(0.12f, 0.12f, 0.12f));

        Part("Hips", PrimitiveType.Cube, Body, new Vector3(0f, 0.92f, 0f), new Vector3(0.34f, 0.16f, 0.2f), trouserMat);
        Part("Torso", PrimitiveType.Cube, Body, new Vector3(0f, 1.22f, 0f), new Vector3(0.4f, 0.46f, 0.22f), shirtMat);
        Part("Head", PrimitiveType.Sphere, Body, new Vector3(0f, 1.58f, 0f), new Vector3(0.22f, 0.24f, 0.22f), skinMat);
        if (Helmet)
        {
            Part("Helmet", PrimitiveType.Sphere, Body, new Vector3(0f, 1.62f, 0.01f), new Vector3(0.26f, 0.22f, 0.26f), helmetMat);
            Part("Peak", PrimitiveType.Cube, Body, new Vector3(0f, 1.56f, 0.14f), new Vector3(0.2f, 0.03f, 0.12f), helmetMat);
        }

        Part("LeftArm", PrimitiveType.Capsule, Body, new Vector3(-0.28f, 1.2f, 0f), new Vector3(0.1f, 0.22f, 0.1f), shirtMat);
        Part("RightArm", PrimitiveType.Capsule, Body, new Vector3(0.28f, 1.2f, 0f), new Vector3(0.1f, 0.22f, 0.1f), shirtMat);
        Part("LeftHand", PrimitiveType.Sphere, Body, new Vector3(-0.3f, 0.96f, 0.04f), new Vector3(0.09f, 0.09f, 0.09f), skinMat);
        Part("RightHand", PrimitiveType.Sphere, Body, new Vector3(0.3f, 0.96f, 0.04f), new Vector3(0.09f, 0.09f, 0.09f), skinMat);
        Part("LeftThigh", PrimitiveType.Capsule, Body, new Vector3(-0.1f, 0.68f, 0f), new Vector3(0.12f, 0.2f, 0.12f), trouserMat);
        Part("RightThigh", PrimitiveType.Capsule, Body, new Vector3(0.1f, 0.68f, 0f), new Vector3(0.12f, 0.2f, 0.12f), trouserMat);
        Part("LeftShin", PrimitiveType.Capsule, Body, new Vector3(-0.1f, 0.34f, 0f), new Vector3(0.1f, 0.18f, 0.1f), pads ? padMat : trouserMat);
        Part("RightShin", PrimitiveType.Capsule, Body, new Vector3(0.1f, 0.34f, 0f), new Vector3(0.1f, 0.18f, 0.1f), pads ? padMat : trouserMat);
        Part("LeftShoe", PrimitiveType.Cube, Body, new Vector3(-0.1f, 0.06f, 0.04f), new Vector3(0.12f, 0.08f, 0.22f), shoeMat);
        Part("RightShoe", PrimitiveType.Cube, Body, new Vector3(0.1f, 0.06f, 0.04f), new Vector3(0.12f, 0.08f, 0.22f), shoeMat);
    }

    static void Part(string name, PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
    {
        GameObject part = GameObject.CreatePrimitive(type);
        part.name = name;
        part.transform.SetParent(parent, false);
        part.transform.localPosition = localPosition;
        part.transform.localScale = scale;
        part.GetComponent<Renderer>().sharedMaterial = material;
        Collider collider = part.GetComponent<Collider>();
        if (collider != null)
        {
            DestroyImmediate(collider);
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
