using UnityEngine;

public class GreyboxBootstrap : MonoBehaviour
{
    public static GreyboxBootstrap BuildIfNeeded()
    {
        GreyboxBootstrap existing = FindAnyObjectByType<GreyboxBootstrap>();
        if (existing != null)
        {
            return existing;
        }

        GameObject root = new GameObject("GreyboxBootstrap");
        return root.AddComponent<GreyboxBootstrap>();
    }

    void Awake()
    {
        if (FindAnyObjectByType<BallPrototypeDirector>() != null)
        {
            return;
        }

        BuildWorld();
    }

    void BuildWorld()
    {
        Physics.defaultSolverIterations = 12;
        Time.fixedDeltaTime = 0.01f;

        Material pitchMat = MakeMaterial(new Color(0.62f, 0.52f, 0.32f));
        Material grassMat = MakeMaterial(new Color(0.18f, 0.42f, 0.18f));
        Material creaseMat = MakeMaterial(new Color(0.92f, 0.92f, 0.88f));
        Material stumpMat = MakeMaterial(new Color(0.86f, 0.74f, 0.42f));
        Material ballMat = MakeMaterial(new Color(0.72f, 0.12f, 0.12f));
        Material batMat = MakeMaterial(new Color(0.76f, 0.62f, 0.38f));
        Material batterMat = MakeMaterial(new Color(0.15f, 0.28f, 0.42f));

        GameObject ground = new GameObject("Ground");
        ground.transform.position = new Vector3(0f, -1f, 0f);
        BoxCollider groundBox = ground.AddComponent<BoxCollider>();
        groundBox.size = new Vector3(PitchDimensions.OutfieldRadius * 2.2f, 2f, PitchDimensions.OutfieldRadius * 2.2f);
        ground.AddComponent<PitchSurface>();
        SetBounce(ground, 0.35f, 0.55f);

        GameObject outfield = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        outfield.name = "Outfield";
        outfield.transform.position = new Vector3(0f, -0.05f, 0f);
        outfield.transform.localScale = new Vector3(PitchDimensions.OutfieldRadius * 2f, 0.05f, PitchDimensions.OutfieldRadius * 2f);
        outfield.GetComponent<Renderer>().sharedMaterial = grassMat;
        DestroyNow(outfield.GetComponent<Collider>());

        GameObject pitchCollider = new GameObject("PitchCollider");
        pitchCollider.transform.position = new Vector3(0f, -0.12f, 0f);
        BoxCollider pitchBox = pitchCollider.AddComponent<BoxCollider>();
        pitchBox.size = new Vector3(PitchDimensions.Width, 0.3f, PitchDimensions.Length);
        pitchCollider.AddComponent<PitchSurface>();
        SetBounce(pitchCollider, 0.58f, 0.35f);

        GameObject pitch = GameObject.CreatePrimitive(PrimitiveType.Cube);
        pitch.name = "Pitch";
        pitch.transform.position = new Vector3(0f, 0.01f, 0f);
        pitch.transform.localScale = new Vector3(PitchDimensions.Width, 0.04f, PitchDimensions.Length);
        pitch.GetComponent<Renderer>().sharedMaterial = pitchMat;
        DestroyNow(pitch.GetComponent<Collider>());

        CreateCrease("BowlingCrease", new Vector3(0f, 0.035f, -PitchDimensions.HalfLength), creaseMat);
        CreateCrease("BattingCrease", new Vector3(0f, 0.035f, PitchDimensions.HalfLength - PitchDimensions.PoppingCrease), creaseMat);

        StumpWicket wicket = CreateWicket(PitchDimensions.BatterStumps, stumpMat, true);
        CreateWicket(PitchDimensions.BowlerStumps, stumpMat, false);

        GameObject batter = GameObject.CreatePrimitive(PrimitiveType.Capsule);
        batter.name = "Batter";
        batter.transform.position = PitchDimensions.BatterCrease + new Vector3(-0.85f, 0.9f, 0.15f);
        batter.GetComponent<Renderer>().sharedMaterial = batterMat;
        DestroyNow(batter.GetComponent<Collider>());

        GameObject bat = GameObject.CreatePrimitive(PrimitiveType.Cube);
        bat.name = "Bat";
        bat.transform.SetParent(batter.transform, false);
        bat.transform.localPosition = new Vector3(0.28f, -0.15f, 0.18f);
        bat.transform.localScale = new Vector3(0.12f, 0.86f, 0.07f);
        bat.GetComponent<Renderer>().sharedMaterial = batMat;
        DestroyNow(bat.GetComponent<Collider>());

        GameObject hit = new GameObject("BatHitBox");
        hit.transform.SetParent(batter.transform, false);
        hit.transform.localPosition = new Vector3(0.28f, -0.15f, 0.55f);
        BoxCollider hitBox = hit.AddComponent<BoxCollider>();
        hitBox.isTrigger = true;
        hitBox.size = new Vector3(1.35f, 1.2f, 1.8f);

        BatSwing swing = batter.AddComponent<BatSwing>();
        swing.BatVisual = bat.transform;
        swing.HitBox = hitBox;
        BatHitRelay relay = hit.AddComponent<BatHitRelay>();
        relay.Swing = swing;

        GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballObject.name = "Ball";
        ballObject.transform.position = PitchDimensions.BowlerRelease;
        ballObject.transform.localScale = Vector3.one * 0.16f;
        ballObject.GetComponent<Renderer>().sharedMaterial = ballMat;
        Rigidbody body = ballObject.AddComponent<Rigidbody>();
        body.mass = 0.16f;
        CricketBall ball = ballObject.AddComponent<CricketBall>();
        TrailRenderer trail = ballObject.AddComponent<TrailRenderer>();
        trail.time = 0.7f;
        trail.startWidth = 0.12f;
        trail.endWidth = 0.03f;
        trail.material = MakeMaterial(new Color(1f, 0.85f, 0.4f, 0.8f));

        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("BroadcastCamera");
            camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
        }

        camera.transform.position = new Vector3(1.8f, 4.4f, -13.6f);
        camera.fieldOfView = 48f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 200f;
        BroadcastFollowCamera follow = camera.gameObject.GetComponent<BroadcastFollowCamera>();
        if (follow == null)
        {
            follow = camera.gameObject.AddComponent<BroadcastFollowCamera>();
        }

        follow.Ball = ball.transform;

        Light sun = FindAnyObjectByType<Light>();
        if (sun != null)
        {
            sun.transform.rotation = Quaternion.Euler(42f, -30f, 0f);
            sun.intensity = 1.15f;
        }

        BallPrototypeDirector director = gameObject.AddComponent<BallPrototypeDirector>();
        director.Ball = ball;
        director.Bat = swing;
        director.Wicket = wicket;
        wicket.Director = director;

        TimingMeterHud hud = gameObject.AddComponent<TimingMeterHud>();
        hud.Director = director;
        hud.Ball = ball.transform;
        hud.Batter = batter.transform;
        hud.Stumps = wicket.transform;
        director.Hud = hud;

        if (GetComponent<Phase1SelfTest>() == null && Phase1SelfTest.ShouldRun())
        {
            gameObject.AddComponent<Phase1SelfTest>().Director = director;
        }
    }

    static StumpWicket CreateWicket(Vector3 basePosition, Material material, bool solidStumps)
    {
        GameObject root = new GameObject(basePosition.z > 0f ? "BatterWicket" : "BowlerWicket");
        root.transform.position = basePosition;

        Transform[] stumps = new Transform[3];
        float spacing = PitchDimensions.StumpWidth * 0.5f;
        for (int i = 0; i < 3; i++)
        {
            GameObject stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stump.name = "Stump" + i;
            stump.transform.SetParent(root.transform, false);
            stump.transform.localPosition = new Vector3((i - 1) * spacing, PitchDimensions.StumpHeight * 0.5f, 0f);
            stump.transform.localScale = new Vector3(PitchDimensions.StumpRadius * 5f, PitchDimensions.StumpHeight * 0.55f, PitchDimensions.StumpRadius * 5f);
            stump.GetComponent<Renderer>().sharedMaterial = material;
            if (!solidStumps)
            {
                DestroyNow(stump.GetComponent<Collider>());
            }

            stumps[i] = stump.transform;
        }

        Transform[] bails = new Transform[2];
        for (int i = 0; i < 2; i++)
        {
            GameObject bail = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            bail.name = "Bail" + i;
            bail.transform.SetParent(root.transform, false);
            bail.transform.localPosition = new Vector3((i == 0 ? -0.5f : 0.5f) * spacing, PitchDimensions.StumpHeight + 0.01f, 0f);
            bail.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            bail.transform.localScale = new Vector3(0.02f, spacing * 0.5f, 0.02f);
            bail.GetComponent<Renderer>().sharedMaterial = material;
            DestroyNow(bail.GetComponent<Collider>());
            bails[i] = bail.transform;
        }

        StumpWicket wicket = root.AddComponent<StumpWicket>();
        wicket.Stumps = stumps;
        wicket.Bails = bails;

        if (solidStumps)
        {
            BoxCollider trigger = root.AddComponent<BoxCollider>();
            trigger.isTrigger = true;
            trigger.center = new Vector3(0f, PitchDimensions.StumpHeight * 0.5f, 0f);
            trigger.size = new Vector3(PitchDimensions.StumpWidth + 0.04f, PitchDimensions.StumpHeight + 0.04f, 0.08f);
        }

        return wicket;
    }

    static void CreateCrease(string name, Vector3 position, Material material)
    {
        GameObject crease = GameObject.CreatePrimitive(PrimitiveType.Cube);
        crease.name = name;
        crease.transform.position = position;
        crease.transform.localScale = new Vector3(PitchDimensions.Width + 0.4f, 0.01f, 0.04f);
        crease.GetComponent<Renderer>().sharedMaterial = material;
        DestroyNow(crease.GetComponent<Collider>());
    }

    static void SetBounce(GameObject target, float bounce, float friction)
    {
        PhysicsMaterial material = new PhysicsMaterial(target.name + "Surface")
        {
            bounciness = bounce,
            dynamicFriction = friction,
            staticFriction = friction,
            bounceCombine = PhysicsMaterialCombine.Maximum,
            frictionCombine = PhysicsMaterialCombine.Average
        };
        target.GetComponent<Collider>().material = material;
    }

    static void DestroyNow(Object target)
    {
        if (target != null)
        {
            DestroyImmediate(target);
        }
    }

    static Material MakeMaterial(Color color)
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
