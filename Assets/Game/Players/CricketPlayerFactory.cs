using UnityEngine;

public static class CricketPlayerFactory
{
    public static GameObject Spawn(string name, Vector3 position, CricketRole role, CatalogPlayer player, int number, Color primary, Color secondary, Transform bat, bool nonStriker = false)
    {
        bool leftHanded = player != null && player.battingHand == "left";
        GameObject approved = role == CricketRole.Batter && !leftHanded && !nonStriker
            ? Resources.Load<GameObject>(V11BatterMotion.ResourcePath) : null;
        GameObject roleAsset = role == CricketRole.Bowler || role == CricketRole.Fielder
            ? Resources.Load<GameObject>(AthleteMotion.ResourcePath) : null;
        GameObject prefab = approved != null ? approved : roleAsset != null ? roleAsset : Resources.Load<GameObject>("CricketPlayer");
        GameObject instance;
        if (prefab != null)
        {
            instance = Object.Instantiate(prefab);
        }
        else
        {
            instance = LoadModel();
        }

        if (instance == null)
        {
            instance = new GameObject(name);
            PlayerFigure.Attach(instance.transform, primary, primary, new Color(0.72f, 0.52f, 0.38f), primary, role == CricketRole.Batter || role == CricketRole.Keeper, role == CricketRole.Batter);
            instance.transform.position = position;
            instance.name = name;
            return instance;
        }

        instance.name = name;
        instance.transform.position = new Vector3(position.x, 0f, position.z);
        instance.transform.rotation = role == CricketRole.Batter ? Quaternion.LookRotation(Vector3.back) : Quaternion.LookRotation(Vector3.forward);
        NormalizeHeight(instance);
        // Optional drop-in skin/uniform assets; no action or equipment
        // transform changes. Bind-pose validation rejects mismatched rigs.
        AthleteAppearance.Apply(instance, approved != null ? "Appearance/V11_Striker_Visual" :
            roleAsset != null ? "Appearance/RoleAthlete_Visual" : "Appearance/LegacyAthlete_Visual");
        Animator animator = instance.GetComponent<Animator>();
        if (animator == null)
        {
            animator = instance.AddComponent<Animator>();
        }

        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        animator.applyRootMotion = false;
        if (animator.avatar != null && animator.avatar.isHuman)
        {
            animator.avatar = null;
        }

        CricketPlayerController controller = instance.GetComponent<CricketPlayerController>();
        if (controller == null)
        {
            controller = instance.AddComponent<CricketPlayerController>();
        }

        if (approved != null)
        {
            V11BatterMotion motion = instance.AddComponent<V11BatterMotion>();
            if (!motion.Initialize(Resources.LoadAll<AnimationClip>(V11BatterMotion.ResourcePath)))
            {
                Debug.LogError("V11 FBX is missing its expected animations or rig; using the legacy model.");
                Object.Destroy(instance);
                return SpawnLegacy(name, position, role, player, number, primary, secondary, bat);
            }
            if (bat != null) bat.gameObject.SetActive(false);
        }

        if (roleAsset != null && approved == null)
        {
            var roleMotion = instance.AddComponent<AthleteMotion>();
            if (!roleMotion.Initialize()) Debug.LogError("Realism role FBX missing named animation clips or hand rig.");
        }
        controller.Configure(role, player, number, primary, secondary);
        if (controller.Animation != null && (nonStriker || role == CricketRole.Bowler))
        {
            controller.Animation.NonStriker = nonStriker;
            // Face the pitch using the rig's actual foot/toe direction,
            // which is not necessarily the FBX object's +Z axis.
            if (controller.Animation.HasRolePose)
            {
                Vector3 actual = Vector3.ProjectOnPlane(controller.Animation.ModelForward, Vector3.up);
                if (actual.sqrMagnitude > .001f)
                    instance.transform.rotation = Quaternion.FromToRotation(actual.normalized, Vector3.forward) * instance.transform.rotation;
            }
        }
        KeepMeshesVisible(instance);
        if (instance.GetComponent<CricketPlayerGrounding>() == null)
        {
            instance.AddComponent<CricketPlayerGrounding>();
        }

        if (approved == null && role == CricketRole.Batter && bat != null)
        {
            BatGripController grip = instance.GetComponent<BatGripController>();
            if (grip == null)
            {
                grip = instance.AddComponent<BatGripController>();
            }

            bool left = player != null && player.battingHand == "left";
            grip.Bind(bat, animator, left);
            BattingIKController ik = instance.GetComponent<BattingIKController>();
            if (ik == null)
            {
                ik = instance.AddComponent<BattingIKController>();
            }

            ik.Grip = grip;
            controller.Grip = grip;
            controller.Ik = ik;
        }

        return instance;
    }

    // Do not reselect the malformed V11 asset during fallback.
    static GameObject SpawnLegacy(string name, Vector3 position, CricketRole role, CatalogPlayer player, int number, Color primary, Color secondary, Transform bat)
    {
        GameObject fallback = new GameObject(name);
        fallback.transform.position = position;
        PlayerFigure.Attach(fallback.transform, primary, primary, new Color(0.72f, 0.52f, 0.38f), primary, role == CricketRole.Batter, role == CricketRole.Batter);
        return fallback;
    }

    public static void KeepMeshesVisible(GameObject instance)
    {
        SkinnedMeshRenderer[] skins = instance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
        for (int i = 0; i < skins.Length; i++)
        {
            if (skins[i] == null)
            {
                continue;
            }

            skins[i].updateWhenOffscreen = true;
            float scale = Mathf.Max(0.0001f, skins[i].transform.lossyScale.y);
            float worldLongest = Mathf.Max(skins[i].localBounds.size.x, Mathf.Max(skins[i].localBounds.size.y, skins[i].localBounds.size.z)) * scale;
            if (worldLongest < 2.4f)
            {
                float localSpan = 2.6f / scale;
                skins[i].localBounds = new Bounds(skins[i].localBounds.center, new Vector3(localSpan, localSpan, localSpan));
            }
        }
    }

    static void NormalizeHeight(GameObject instance)
    {
        Renderer[] renderers = instance.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (renderers.Length == 0)
        {
            return;
        }

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
        {
            bounds.Encapsulate(renderers[i].bounds);
        }

        if (bounds.size.y < 0.2f || bounds.size.y > 3.2f)
        {
            float scale = 1.845f / Mathf.Max(0.01f, bounds.size.y);
            instance.transform.localScale = instance.transform.localScale * scale;
        }
    }

    static GameObject LoadModel()
    {
#if UNITY_EDITOR
        string path = Application.isMobilePlatform
            ? "Assets/Cricket/Characters/Models/CricketBatsman_Mobile.fbx"
            : "Assets/Cricket/Characters/Models/CricketBatsman.fbx";
        GameObject model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
        if (model != null)
        {
            return Object.Instantiate(model);
        }
#endif
        return null;
    }
}
