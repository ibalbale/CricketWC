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
        Material ballMat = MakeMaterial(new Color(0.98f, 0.96f, 0.88f));
        Material batBladeMat = MakeMaterial(new Color(0.93f, 0.78f, 0.42f));
        Material batHandleMat = MakeMaterial(new Color(0.18f, 0.12f, 0.08f));
        Material shadowMat = MakeMaterial(new Color(0.05f, 0.05f, 0.05f, 0.85f));

        GameObject ground = new GameObject("Ground");
        ground.transform.position = new Vector3(0f, -1f, 0f);
        BoxCollider groundBox = ground.AddComponent<BoxCollider>();
        groundBox.size = new Vector3(220f, 2f, 220f);
        ground.AddComponent<PitchSurface>();
        SetBounce(ground, 0.28f, 0.24f);

        bool venueLoaded = StrikeParkVenue.Build();
        if (!venueLoaded)
        {
            GameObject outfield = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            outfield.name = "Outfield";
            outfield.transform.position = new Vector3(0f, -0.05f, 0f);
            outfield.transform.localScale = new Vector3(PitchDimensions.OutfieldRadius * 2f, 0.05f, PitchDimensions.OutfieldRadius * 2f);
            outfield.GetComponent<Renderer>().sharedMaterial = grassMat;
            DestroyNow(outfield.GetComponent<Collider>());

            Material stoneMat = MakeMaterial(new Color(0.72f, 0.7f, 0.64f));
            Material seatMat = MakeMaterial(new Color(0.12f, 0.38f, 0.4f));
            Material ropeMat = MakeMaterial(new Color(0.92f, 0.9f, 0.82f));
            Material screenMat = MakeMaterial(new Color(0.94f, 0.94f, 0.9f));
            Material waterMat = MakeMaterial(new Color(0.16f, 0.38f, 0.52f));
            KingswaterStadium.Build(grassMat, stoneMat, seatMat, ropeMat, screenMat, waterMat);
        }

        GameObject pitchCollider = new GameObject("PitchCollider");
        pitchCollider.transform.position = new Vector3(0f, -0.12f, 0f);
        BoxCollider pitchBox = pitchCollider.AddComponent<BoxCollider>();
        pitchBox.size = new Vector3(PitchDimensions.Width, 0.3f, PitchDimensions.Length);
        pitchCollider.AddComponent<PitchSurface>();
        SetBounce(pitchCollider, 0.58f, 0.35f);

        if (!venueLoaded)
        {
            GameObject pitch = GameObject.CreatePrimitive(PrimitiveType.Cube);
            pitch.name = "Pitch";
            pitch.transform.position = new Vector3(0f, 0.01f, 0f);
            pitch.transform.localScale = new Vector3(PitchDimensions.Width, 0.04f, PitchDimensions.Length);
            pitch.GetComponent<Renderer>().sharedMaterial = pitchMat;
            DestroyNow(pitch.GetComponent<Collider>());

            CreateCrease("BowlingCrease", new Vector3(0f, 0.035f, -PitchDimensions.HalfLength), creaseMat);
            CreateCrease("BattingCrease", new Vector3(0f, 0.035f, PitchDimensions.HalfLength - PitchDimensions.PoppingCrease), creaseMat);
        }

        StumpWicket wicket = CreateWicket(PitchDimensions.BatterStumps, stumpMat, true);
        StumpWicket bowlerWicket = CreateWicket(PitchDimensions.BowlerStumps, stumpMat, true);
        bowlerWicket.SetArmed(false);
        if (venueLoaded)
        {
            StrikeParkVenue.HideStaticWickets();
        }

        Color kingsTeal = new Color(0.055f, 0.486f, 0.482f);
        Color kingsGold = new Color(0.831f, 0.627f, 0.09f);
        Color falconMaroon = new Color(0.478f, 0.122f, 0.169f);
        Color falconCream = new Color(0.953f, 0.902f, 0.784f);
        Color skin = new Color(0.72f, 0.52f, 0.38f);

        System.Collections.Generic.List<CatalogPlayer> kings = PlayerCatalog.LoadTeam("harbor-kings");
        System.Collections.Generic.List<CatalogPlayer> falcons = PlayerCatalog.LoadTeam("ridge-falcons");
        CatalogPlayer striker = kings.Count > 0 ? kings[0] : null;
        CatalogPlayer partner = kings.Count > 1 ? kings[1] : null;

        GameObject batter = new GameObject("Batter");
        batter.name = "Batter";
        batter.transform.position = PitchDimensions.BatterCrease + new Vector3(-0.7f, 0f, 0.05f);
        batter.transform.rotation = Quaternion.identity;
        Transform bat = CreateBat(batter.transform, batBladeMat, batHandleMat);
        GameObject batterModel = CricketPlayerFactory.Spawn("BatterModel", batter.transform.position, CricketRole.Batter, striker, 1, kingsTeal, kingsGold, bat);
        batterModel.transform.SetParent(batter.transform, true);
        batterModel.transform.localPosition = Vector3.zero;
        batterModel.transform.localRotation = Quaternion.LookRotation(Vector3.back);
        PlayerFigure batterFigure = batter.GetComponentInChildren<PlayerFigure>();
        if (batterFigure != null)
        {
            batterFigure.HoldBat(bat);
        }

        GameObject hit = new GameObject("BatHitBox");
        hit.transform.SetParent(batter.transform, false);
        hit.transform.localPosition = new Vector3(0.45f, 0.7f, 0.7f);
        BoxCollider hitBox = hit.AddComponent<BoxCollider>();
        hitBox.isTrigger = true;
        hitBox.size = new Vector3(1.35f, 1.2f, 1.8f);

        BatSwing swing = batter.AddComponent<BatSwing>();
        swing.BatVisual = bat;
        swing.AssistanceTolerance = .085f;
        swing.HitBox = hitBox;
        swing.Figure = batterFigure;
        swing.Animation = batterModel.GetComponent<CricketPlayerAnimationController>();
        BatHitRelay relay = hit.AddComponent<BatHitRelay>();
        relay.Swing = swing;

        BatterControl batterControl = gameObject.AddComponent<BatterControl>();
        batterControl.Batter = batter.transform;
        // Align the default straight-drive contact point with the bowling
        // line; A/D remains fully adjustable by the player from there.
        V11BatterMotion motion = batterModel.GetComponent<V11BatterMotion>();
        if (motion != null && motion.TryGetContactCenter(ShotDirection.StraightDrive, ShotIntent.Ground, out Vector3 contactCenter))
            batterControl.DefaultX = Mathf.Clamp(batter.transform.position.x - contactCenter.x, batterControl.MinX, batterControl.MaxX);
        batterControl.ResetChosenPosition();

        GameObject marker = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        marker.name = "BowlMarker";
        marker.transform.localScale = new Vector3(0.28f, 0.01f, 0.28f);
        marker.GetComponent<Renderer>().sharedMaterial = creaseMat;
        DestroyNow(marker.GetComponent<Collider>());
        BowlerControl bowlerControl = gameObject.AddComponent<BowlerControl>();
        bowlerControl.Marker = marker.transform;
        bowlerControl.ResetAim();

        CatalogPlayer bowlerPlayer = falcons.Count > 8 ? falcons[8] : falcons.Count > 0 ? falcons[0] : null;
        CatalogPlayer keeperPlayer = falcons.Count > 5 ? falcons[5] : null;
        GameObject bowlerActor = CricketPlayerFactory.Spawn("Bowler", PitchDimensions.BowlerRelease + new Vector3(0f, -2.15f, -1.4f), CricketRole.Bowler, bowlerPlayer, 9, falconMaroon, falconCream, null);
        CricketPlayerFactory.Spawn("Keeper", PitchDimensions.BatterStumps + new Vector3(0f, 0f, 1.6f), CricketRole.Keeper, keeperPlayer, 6, falconMaroon, falconCream, null);
        GameObject nonStriker = CricketPlayerFactory.Spawn("NonStriker", PitchDimensions.BowlerStumps + new Vector3(-1.4f, 0f, 0.4f), CricketRole.Batter, partner, 2, kingsTeal, kingsGold, null, true);
        var reservePose = nonStriker.GetComponentInChildren<CricketPlayerAnimationController>();
        if (reservePose != null && reservePose.HasRolePose)
        {
            Transform supportBat = CreateBat(nonStriker.transform, batBladeMat, batHandleMat);
            supportBat.name = "NonStrikerSupportBat";
            // Use a true-sized handle for the one-handed glove wrap.
            supportBat.Find("Handle").localScale = new Vector3(.036f, .16f, .036f);
            supportBat.Find("Blade").localScale = new Vector3(.11f, .62f, .038f);
            supportBat.Find("Toe").localScale = new Vector3(.105f, .06f, .035f);
            supportBat.gameObject.SetActive(false); // shown only once the grip is positioned
            reservePose.SupportBat = supportBat;
        }

        BatterRun runners = gameObject.AddComponent<BatterRun>();
        runners.Batter = batter.transform;
        runners.NonStriker = nonStriker.transform;
        runners.CaptureHomes();

        FielderPack pack = gameObject.AddComponent<FielderPack>();
        pack.Fielders = CreateFielders(falconMaroon, falconCream, skin);
        pack.ChaseEnabled = !Phase1SelfTest.ShouldRun() && !Phase1LoftTest.ShouldRun();

        GameObject ballObject = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        ballObject.name = "Ball";
        ballObject.transform.position = PitchDimensions.BowlerRelease;
        ballObject.transform.localScale = Vector3.one * (PitchDimensions.BallRadius * 2f);
        ballObject.GetComponent<Renderer>().sharedMaterial = ballMat;
        CricketBallAppearance.Build(ballObject.transform, ballMat);
        Rigidbody body = ballObject.AddComponent<Rigidbody>();
        body.mass = 0.16f;
        CricketBall ball = ballObject.AddComponent<CricketBall>();
        TrailRenderer trail = ballObject.AddComponent<TrailRenderer>();
        trail.time = 0.10f;
        trail.startWidth = 0.013f;
        trail.endWidth = 0.002f;
        trail.material = MakeMaterial(new Color(0.95f, 0.9f, 0.62f));

        GameObject shadow = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        shadow.name = "BallShadow";
        shadow.transform.localScale = new Vector3(0.12f, 0.012f, 0.12f);
        shadow.GetComponent<Renderer>().sharedMaterial = shadowMat;
        DestroyNow(shadow.GetComponent<Collider>());

        BallTracker tracker = gameObject.AddComponent<BallTracker>();
        tracker.Ball = ballObject.transform;
        tracker.Shadow = shadow.transform;

        Camera camera = Camera.main;
        if (camera == null)
        {
            GameObject cameraObject = new GameObject("BroadcastCamera");
            camera = cameraObject.AddComponent<Camera>();
            camera.tag = "MainCamera";
        }

        camera.transform.position = new Vector3(1.8f, 3.8f, 16.6f);
        camera.transform.rotation = Quaternion.LookRotation(new Vector3(-0.35f, 1.15f, 6.2f) - camera.transform.position);
        camera.fieldOfView = 46f;
        camera.nearClipPlane = 0.1f;
        camera.farClipPlane = 200f;
        BroadcastFollowCamera follow = camera.gameObject.GetComponent<BroadcastFollowCamera>();
        if (follow == null)
        {
            follow = camera.gameObject.AddComponent<BroadcastFollowCamera>();
        }

        follow.Ball = ball.transform;
        MatchCameraDirector cameras = camera.gameObject.GetComponent<MatchCameraDirector>();
        if (cameras == null)
        {
            cameras = camera.gameObject.AddComponent<MatchCameraDirector>();
        }

        cameras.Ball = ball.transform;
        cameras.Batter = batter.transform;
        cameras.Broadcast = follow;
        cameras.SetMode(MatchCameraMode.Broadcast);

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
        director.BatterControl = batterControl;
        director.Bowler = bowlerControl;
        director.Cameras = cameras;
        director.Fielders = pack;
        director.Runners = runners;
        director.BowlerWicket = bowlerWicket;
        director.BatterActor = batter.transform;
        director.BowlerActor = bowlerActor.transform;
        if (motion == null || !motion.Ready || bowlerActor.GetComponentInChildren<AthleteMotion>() == null || !venueLoaded)
            Debug.LogWarning("Realism over asset pack is incomplete. Use Cricket > Install Realism Over Asset Pack; fallback meshes are not the visual benchmark.");
        batterControl.Director = director;
        cameras.Director = director;
        follow.Director = director;
        follow.Batter = batter.transform;
        tracker.Director = director;

        ShotDirectionController shotDirection = gameObject.AddComponent<ShotDirectionController>();
        shotDirection.LeftHanded = motion == null && striker != null && striker.battingHand == "left";
        director.ShotDirection = shotDirection;

        GameObject radarObject = new GameObject("ShotRadar");
        ShotRadarController radar = radarObject.AddComponent<ShotRadarController>();
        radar.Batter = batter.transform;
        radar.Direction = shotDirection;
        radar.SectorOpacity = 0.5f;
        radar.Build();
        director.Radar = radar;

        BoundaryDetector boundary = gameObject.AddComponent<BoundaryDetector>();
        boundary.Ball = ball;
        boundary.Director = director;
        director.Boundary = boundary;

        ScoreboardManager scoreboard = gameObject.AddComponent<ScoreboardManager>();
        director.Scoreboard = scoreboard;

        AudioManager audio = gameObject.AddComponent<AudioManager>();
        audio.Build();
        director.Audio = audio;

        CrowdReactionManager crowd = gameObject.AddComponent<CrowdReactionManager>();
        GameObject crowdRoot = GameObject.Find("Crowd");
        crowd.Crowd = crowdRoot != null ? crowdRoot.GetComponent<CrowdBob>() : null;
        crowd.Audio = audio;
        director.Crowd = crowd;

        CameraManager presentation = camera.gameObject.AddComponent<CameraManager>();
        presentation.Gameplay = cameras;
        presentation.Ball = ball.transform;
        presentation.Batter = batter.transform;
        presentation.Bowler = bowlerActor.transform;
        director.PresentationCamera = presentation;

        ReplayManager replay = gameObject.AddComponent<ReplayManager>();
        replay.Ball = ball.transform;
        replay.Lens = camera;
        director.Replay = replay;

        BattingController batting = gameObject.AddComponent<BattingController>();
        batting.Legacy = batterControl;
        batting.Direction = shotDirection;
        batting.Attributes = batterModel.GetComponent<CricketPlayerAttributes>();
        director.Batting = batting;

        PlayerEntryExitController walk = gameObject.AddComponent<PlayerEntryExitController>();
        walk.Animation = batterModel.GetComponent<CricketPlayerAnimationController>();
        director.Walk = walk;

        PlayerCelebrationController celebration = gameObject.AddComponent<PlayerCelebrationController>();
        celebration.Animation = batterModel.GetComponent<CricketPlayerAnimationController>();
        celebration.Bowler = bowlerActor.transform;
        celebration.Fielders = System.Array.ConvertAll(pack.Fielders, f => f != null ? f.transform : null);
        director.Celebration = celebration;

        ballObject.AddComponent<BallPhysicsController>().Ball = ball;
        WicketDetector wicketDetector = gameObject.AddComponent<WicketDetector>();
        wicketDetector.Bind(wicket, director);
        pack.Ball = ball;
        pack.Director = director;
        wicket.Director = director;
        bowlerWicket.Director = director;

        gameObject.AddComponent<DeviceProfilerHud>();
        TimingMeterHud hud = gameObject.AddComponent<TimingMeterHud>();
        hud.Director = director;
        hud.Ball = ball.transform;
        hud.Batter = batter.transform;
        hud.Bat = bat;
        hud.Stumps = wicket.transform;
        director.Hud = hud;

        if (RealismOverSmokeTest.ShouldRun()) gameObject.AddComponent<RealismOverSmokeTest>().Director = director;

        if (GetComponent<Phase1SelfTest>() == null && Phase1SelfTest.ShouldRun())
        {
            gameObject.AddComponent<Phase1SelfTest>().Director = director;
        }

        if (GetComponent<Phase1LoftTest>() == null && Phase1LoftTest.ShouldRun())
        {
            gameObject.AddComponent<Phase1LoftTest>().Director = director;
        }

        if (GetComponent<Phase2SelfTest>() == null && Phase2SelfTest.ShouldRun())
        {
            gameObject.AddComponent<Phase2SelfTest>().Director = director;
        }

        if (GetComponent<Phase3SelfTest>() == null && Phase3SelfTest.ShouldRun())
        {
            gameObject.AddComponent<Phase3SelfTest>().Director = director;
        }

        if (GetComponent<Phase4SelfTest>() == null && Phase4SelfTest.ShouldRun())
        {
            gameObject.AddComponent<Phase4SelfTest>().Director = director;
        }
    }

    static void CreatePlayer(string name, Vector3 position, Color shirt, Color trousers, Color skin, Color helmet, bool withHelmet, bool pads)
    {
        GameObject root = new GameObject(name);
        root.transform.position = position;
        PlayerFigure.Attach(root.transform, shirt, trousers, skin, helmet, withHelmet, pads);
    }

    static CatalogPlayer FieldingPlayer(int index)
    {
        var team = PlayerCatalog.LoadTeam("ridge-falcons");
        int n = 0;
        for (int i = 0; i < team.Count; i++)
        {
            if (i == 5 || i == 8) continue;
            if (n++ == index) return team[i];
        }
        return null;
    }

    static Fielder[] CreateFielders(Color shirt, Color trousers, Color skin)
    {
        string[] names = { "Point", "Cover", "MidOff", "MidOn", "Midwicket", "FineLeg", "LongOff", "DeepSquareLeg", "ThirdMan" };
        Vector3[] homes =
        {
            new Vector3(12f, 0f, 10f),
            new Vector3(14f, 0f, 2f),
            new Vector3(8f, 0f, -4f),
            new Vector3(-8f, 0f, -4f),
            new Vector3(-14f, 0f, 2f),
            new Vector3(-10f, 0f, 12f),
            new Vector3(6f, 0f, -38f),
            new Vector3(-38f, 0f, 7f),
            new Vector3(31f, 0f, 40f)
        };

        Fielder[] fielders = new Fielder[names.Length];
        for (int i = 0; i < names.Length; i++)
        {
            GameObject body = new GameObject(names[i]);
            body.transform.position = homes[i];
            Fielder fielder = body.AddComponent<Fielder>();
            fielder.RoleName = names[i];
            fielder.Home = homes[i];
            GameObject model = CricketPlayerFactory.Spawn(names[i] + "Model", homes[i], CricketRole.Fielder, FieldingPlayer(i), i + 3, shirt, trousers, null);
            model.transform.SetParent(body.transform, true);
            fielder.Figure = body.GetComponentInChildren<PlayerFigure>();
            fielders[i] = fielder;
        }

        return fielders;
    }

    static StumpWicket CreateWicket(Vector3 basePosition, Material material, bool solidStumps)
    {
        GameObject root = new GameObject(basePosition.z > 0f ? "BatterWicket" : "BowlerWicket");
        root.transform.position = basePosition;

        Transform[] stumps = new Transform[3];
        float spacing = (PitchDimensions.StumpWidth - PitchDimensions.StumpRadius * 2f) * .5f;
        for (int i = 0; i < 3; i++)
        {
            GameObject stump = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stump.name = "Stump" + i;
            stump.transform.SetParent(root.transform, false);
            stump.transform.localPosition = new Vector3((i - 1) * spacing, PitchDimensions.StumpHeight * 0.5f, 0f);
            stump.transform.localScale = new Vector3(PitchDimensions.StumpRadius * 2f, PitchDimensions.StumpHeight * .5f, PitchDimensions.StumpRadius * 2f);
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

    static Transform CreateBat(Transform batter, Material bladeMat, Material handleMat)
    {
        GameObject bat = new GameObject("Bat");
        bat.transform.SetParent(batter, false);
        bat.transform.localPosition = new Vector3(0.42f, 0.18f, 0.28f);
        bat.transform.localRotation = Quaternion.Euler(18f, 0f, -12f);

        GameObject handle = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        handle.name = "Handle";
        handle.transform.SetParent(bat.transform, false);
        handle.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        handle.transform.localScale = new Vector3(0.07f, 0.16f, 0.07f);
        handle.GetComponent<Renderer>().sharedMaterial = handleMat;
        DestroyNow(handle.GetComponent<Collider>());

        GameObject blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
        blade.name = "Blade";
        blade.transform.SetParent(bat.transform, false);
        blade.transform.localPosition = new Vector3(0f, -0.18f, 0f);
        blade.transform.localScale = new Vector3(0.16f, 0.62f, 0.07f);
        blade.GetComponent<Renderer>().sharedMaterial = bladeMat;
        DestroyNow(blade.GetComponent<Collider>());

        GameObject toe = GameObject.CreatePrimitive(PrimitiveType.Cube);
        toe.name = "Toe";
        toe.transform.SetParent(bat.transform, false);
        toe.transform.localPosition = new Vector3(0f, -0.5f, 0f);
        toe.transform.localScale = new Vector3(0.15f, 0.06f, 0.065f);
        toe.GetComponent<Renderer>().sharedMaterial = bladeMat;
        DestroyNow(toe.GetComponent<Collider>());

        return bat.transform;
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

    static void HideRenderers(GameObject root)
    {
        Renderer[] renderers = root.GetComponentsInChildren<Renderer>();
        for (int i = 0; i < renderers.Length; i++)
        {
            renderers[i].enabled = false;
        }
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
        return MakeMaterial(color, Color.black);
    }

    static Material MakeMaterial(Color color, Color emission)
    {
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null)
        {
            shader = Shader.Find("Standard");
        }

        Material material = new Material(shader);
        material.color = color;
        if (emission.maxColorComponent > 0.01f)
        {
            material.EnableKeyword("_EMISSION");
            material.SetColor("_EmissionColor", emission);
        }

        return material;
    }
}
