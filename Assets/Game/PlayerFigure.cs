using UnityEngine;

public class PlayerFigure : MonoBehaviour
{
    public Transform Body;
    public Transform RightHand;
    public Transform LeftHand;
    public Transform BatAnchor;
    public bool Helmet = true;

    Vector3 restLocalPosition;
    Quaternion restLocalRotation;
    float stride;
    bool diving;
    float diveUntil;
    bool swinging;
    float swingUntil;
    float swingStarted;
    ShotKind swingShot;
    Transform leftArm;
    Transform rightArm;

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

    public void HoldBat(Transform bat)
    {
        if (bat == null || BatAnchor == null)
        {
            return;
        }

        bat.SetParent(BatAnchor, false);
        bat.localPosition = new Vector3(0.02f, -0.18f, 0.04f);
        bat.localRotation = Quaternion.Euler(12f, 0f, -8f);
    }

    public void PlayShot(ShotKind shot, float duration)
    {
        swinging = true;
        swingShot = shot;
        swingStarted = Time.time;
        swingUntil = Time.time + Mathf.Max(0.12f, duration);
    }

    public void SetMoving(bool moving)
    {
        if (diving || swinging)
        {
            return;
        }

        stride += Time.deltaTime * (moving ? 10f : 2.2f);
        float bob = moving ? Mathf.Abs(Mathf.Sin(stride)) * 0.04f : Mathf.Sin(stride) * 0.01f;
        transform.localPosition = restLocalPosition + Vector3.up * bob;
        if (Body != null)
        {
            Body.localRotation = Quaternion.Euler(moving ? 6f : 2f, 0f, moving ? Mathf.Sin(stride) * 5f : 0f);
        }

        HoldStance();
    }

    public void BeginDive(Vector3 worldTarget)
    {
        diving = true;
        diveUntil = Time.time + 0.55f;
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
        if (swinging)
        {
            AnimateShot();
            return;
        }

        if (!diving)
        {
            HoldStance();
            return;
        }

        float t = 1f - Mathf.Clamp01((diveUntil - Time.time) / 0.55f);
        float pitch = t < 0.5f ? Mathf.Lerp(0f, 62f, t / 0.5f) : Mathf.Lerp(62f, 0f, (t - 0.5f) / 0.5f);
        transform.localRotation = restLocalRotation * Quaternion.Euler(pitch, 0f, 0f);
        transform.localPosition = restLocalPosition;
        if (Time.time >= diveUntil)
        {
            diving = false;
            transform.localRotation = restLocalRotation;
            transform.localPosition = restLocalPosition;
        }
    }

    void AnimateShot()
    {
        float duration = Mathf.Max(0.12f, swingUntil - swingStarted);
        float t = Mathf.Clamp01((Time.time - swingStarted) / duration);
        float swing = Mathf.Sin(t * Mathf.PI);
        if (Body != null)
        {
            Body.localRotation = ShotBody(swingShot, t);
        }

        if (rightArm != null)
        {
            rightArm.localRotation = Quaternion.Euler(ShotArm(swingShot, t), 0f, -18f);
        }

        if (leftArm != null)
        {
            leftArm.localRotation = Quaternion.Euler(ShotArm(swingShot, t) * 0.7f, 0f, 16f);
        }

        if (BatAnchor != null)
        {
            BatAnchor.localRotation = Quaternion.Euler(ShotBat(swingShot, t));
        }

        transform.localPosition = restLocalPosition + Vector3.forward * (swingShot == ShotKind.Drive ? swing * 0.12f : 0f);
        if (Time.time >= swingUntil)
        {
            swinging = false;
            if (Body != null)
            {
                Body.localRotation = Quaternion.identity;
            }

            HoldStance();
            transform.localPosition = restLocalPosition;
        }
    }

    void HoldStance()
    {
        if (rightArm != null)
        {
            rightArm.localRotation = Quaternion.Euler(18f, 8f, -22f);
        }

        if (leftArm != null)
        {
            leftArm.localRotation = Quaternion.Euler(22f, -6f, 18f);
        }

        if (BatAnchor != null)
        {
            BatAnchor.localRotation = Quaternion.Euler(8f, 0f, -6f);
        }
    }

    static Quaternion ShotBody(ShotKind shot, float t)
    {
        switch (shot)
        {
            case ShotKind.Pull:
                return Quaternion.Euler(0f, Mathf.Lerp(-10f, 55f, t), 8f);
            case ShotKind.Cut:
                return Quaternion.Euler(0f, Mathf.Lerp(8f, -50f, t), -6f);
            case ShotKind.Defend:
                return Quaternion.Euler(Mathf.Lerp(4f, 16f, t), 0f, 0f);
            default:
                return Quaternion.Euler(Mathf.Lerp(0f, 12f, t), Mathf.Lerp(-8f, 18f, t), 0f);
        }
    }

    static float ShotArm(ShotKind shot, float t)
    {
        switch (shot)
        {
            case ShotKind.Defend:
                return Mathf.Lerp(18f, 40f, t);
            case ShotKind.Pull:
                return Mathf.Lerp(10f, -50f, t);
            case ShotKind.Cut:
                return Mathf.Lerp(-20f, 35f, t);
            default:
                return Mathf.Lerp(-30f, 55f, t);
        }
    }

    static Vector3 ShotBat(ShotKind shot, float t)
    {
        switch (shot)
        {
            case ShotKind.Defend:
                return new Vector3(Mathf.Lerp(8f, 28f, t), 0f, -6f);
            case ShotKind.Pull:
                return new Vector3(Mathf.Lerp(0f, -20f, t), Mathf.Lerp(0f, 70f, t), 20f);
            case ShotKind.Cut:
                return new Vector3(Mathf.Lerp(0f, 10f, t), Mathf.Lerp(0f, -75f, t), 16f);
            default:
                return new Vector3(Mathf.Lerp(-20f, 35f, t), Mathf.Lerp(-40f, 30f, t), 8f);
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
        Part("Neck", PrimitiveType.Cylinder, Body, new Vector3(0f, 1.48f, 0f), new Vector3(0.08f, 0.05f, 0.08f), skinMat);
        Part("Head", PrimitiveType.Sphere, Body, new Vector3(0f, 1.6f, 0f), new Vector3(0.22f, 0.24f, 0.22f), skinMat);
        if (Helmet)
        {
            Part("Helmet", PrimitiveType.Sphere, Body, new Vector3(0f, 1.64f, 0.01f), new Vector3(0.26f, 0.22f, 0.26f), helmetMat);
            Part("Peak", PrimitiveType.Cube, Body, new Vector3(0f, 1.57f, 0.14f), new Vector3(0.2f, 0.03f, 0.12f), helmetMat);
        }

        leftArm = Part("LeftArm", PrimitiveType.Capsule, Body, new Vector3(-0.28f, 1.2f, 0.02f), new Vector3(0.1f, 0.22f, 0.1f), shirtMat).transform;
        rightArm = Part("RightArm", PrimitiveType.Capsule, Body, new Vector3(0.28f, 1.2f, 0.02f), new Vector3(0.1f, 0.22f, 0.1f), shirtMat).transform;
        LeftHand = Part("LeftHand", PrimitiveType.Sphere, Body, new Vector3(-0.3f, 0.96f, 0.06f), new Vector3(0.09f, 0.09f, 0.09f), skinMat).transform;
        RightHand = Part("RightHand", PrimitiveType.Sphere, Body, new Vector3(0.3f, 0.96f, 0.06f), new Vector3(0.09f, 0.09f, 0.09f), skinMat).transform;
        Part("LeftThigh", PrimitiveType.Capsule, Body, new Vector3(-0.1f, 0.68f, 0f), new Vector3(0.12f, 0.2f, 0.12f), trouserMat);
        Part("RightThigh", PrimitiveType.Capsule, Body, new Vector3(0.1f, 0.68f, 0f), new Vector3(0.12f, 0.2f, 0.12f), trouserMat);
        Part("LeftShin", PrimitiveType.Capsule, Body, new Vector3(-0.1f, 0.34f, 0f), new Vector3(0.1f, 0.18f, 0.1f), pads ? padMat : trouserMat);
        Part("RightShin", PrimitiveType.Capsule, Body, new Vector3(0.1f, 0.34f, 0f), new Vector3(0.1f, 0.18f, 0.1f), pads ? padMat : trouserMat);
        Part("LeftShoe", PrimitiveType.Cube, Body, new Vector3(-0.1f, 0.06f, 0.04f), new Vector3(0.12f, 0.08f, 0.22f), shoeMat);
        Part("RightShoe", PrimitiveType.Cube, Body, new Vector3(0.1f, 0.06f, 0.04f), new Vector3(0.12f, 0.08f, 0.22f), shoeMat);

        BatAnchor = new GameObject("BatAnchor").transform;
        BatAnchor.SetParent(Body, false);
        BatAnchor.localPosition = new Vector3(0.22f, 0.98f, 0.12f);
        HoldStance();
    }

    static GameObject Part(string name, PrimitiveType type, Transform parent, Vector3 localPosition, Vector3 scale, Material material)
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

        return part;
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
