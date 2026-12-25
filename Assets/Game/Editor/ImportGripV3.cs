using System;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ImportGripV3
{
    public const string Root = "Assets/Cricket/GripV3";
    public const string AnimatedPath = Root + "/CricketBatsman_Animated_GripV3.fbx";
    public const string ModelPath = Root + "/Models/CricketBatsman_GripV3.fbx";
    public const string ControllerPath = Root + "/GripV3Batter.controller";
    public const string PrefabPath = "Assets/Resources/GripV3Batter.prefab";

    [MenuItem("Cricket/Import Grip V3")]
    public static void Run()
    {
        ConfigureAll();
        BuildControllerAndPrefab();
        AssetDatabase.SaveAssets();
        Debug.Log("GRIPV3_IMPORT_DONE");
    }

    public static bool IsGripV3Asset(string assetPath)
    {
        return !string.IsNullOrEmpty(assetPath) && assetPath.Replace('\\', '/').StartsWith(Root, StringComparison.OrdinalIgnoreCase);
    }

    public static void ConfigureAll()
    {
        ConfigureModel(ModelPath, true);
        ConfigureModel(Root + "/Models/CricketBatsman_Mobile_GripV3.fbx", true);
        ConfigureModel(AnimatedPath, true);
        string[] clips = Directory.GetFiles(Root + "/Clips", "*.fbx");
        Avatar avatar = LoadAvatar(ModelPath) ?? LoadAvatar(AnimatedPath);
        for (int i = 0; i < clips.Length; i++)
        {
            ConfigureClip(ToAssetPath(clips[i]), avatar);
        }
    }

    static void ConfigureModel(string path, bool createAvatar)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("Missing Grip V3 model " + path);
            return;
        }

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = createAvatar ? ModelImporterAvatarSetup.CreateFromThisModel : ModelImporterAvatarSetup.NoAvatar;
        importer.sourceAvatar = null;
        importer.importAnimation = true;
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.SaveAndReimport();
        importer = AssetImporter.GetAtPath(path) as ModelImporter;
        BakeClips(importer);
        importer.SaveAndReimport();
    }

    static void ConfigureClip(string path, Avatar avatar)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            return;
        }

        importer.animationType = ModelImporterAnimationType.Generic;
        if (avatar != null)
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CopyFromOther;
            importer.sourceAvatar = avatar;
        }
        else
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }

        importer.importAnimation = true;
        importer.SaveAndReimport();
        importer = AssetImporter.GetAtPath(path) as ModelImporter;
        BakeClips(importer);
        importer.SaveAndReimport();
    }

    static void BakeClips(ModelImporter importer)
    {
        if (importer == null)
        {
            return;
        }

        ModelImporterClipAnimation[] clips = importer.clipAnimations;
        if (clips == null || clips.Length == 0)
        {
            clips = importer.defaultClipAnimations;
        }

        if (clips == null)
        {
            return;
        }

        for (int i = 0; i < clips.Length; i++)
        {
            string name = (clips[i].name ?? string.Empty).ToLowerInvariant();
            clips[i].lockRootRotation = true;
            clips[i].lockRootHeightY = true;
            clips[i].lockRootPositionXZ = true;
            clips[i].keepOriginalOrientation = true;
            clips[i].keepOriginalPositionY = true;
            clips[i].keepOriginalPositionXZ = true;
            clips[i].loopTime = name.Contains("idle") || name.Contains("walk") || name.Contains("raised") || name.Contains("reference");
        }

        importer.clipAnimations = clips;
    }

    static void BuildControllerAndPrefab()
    {
        AnimatorController controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null)
        {
            controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        }

        while (controller.parameters.Length > 0)
        {
            controller.RemoveParameter(0);
        }

        AnimatorStateMachine machine = controller.layers[0].stateMachine;
        ChildAnimatorState[] existing = machine.states;
        for (int i = 0; i < existing.Length; i++)
        {
            if (existing[i].state != null)
            {
                machine.RemoveState(existing[i].state);
            }
        }

        AnimationClip idle = FindClip("Batting_Idle") ?? FindClip("idle");
        AnimatorState idleState = machine.AddState("Idle");
        idleState.motion = idle;
        machine.defaultState = idleState;
        AddState(machine, "Walk", FindClip("Walk_With_Bat") ?? FindClip("walk"));
        AddState(machine, "StraightDrive", FindClip("Straight_Drive"));
        AddState(machine, "CoverDrive", FindClip("Cover_Drive"));
        AddState(machine, "Pull", FindClip("Pull_Shot"));
        AddState(machine, "Lofted", FindClip("Lofted_Cover_Drive"));
        AddState(machine, "Raised", FindClip("Grip_Reference_Raised"));
        EditorUtility.SetDirty(controller);

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(AnimatedPath) ?? AssetDatabase.LoadAssetAtPath<GameObject>(ModelPath);
        if (model == null)
        {
            Debug.LogError("Grip V3 model failed to load");
            return;
        }

        GameObject instance = UnityEngine.Object.Instantiate(model);
        instance.name = "GripV3Batter";
        Animator animator = instance.GetComponent<Animator>();
        if (animator == null)
        {
            animator = instance.AddComponent<Animator>();
        }

        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        Directory.CreateDirectory("Assets/Resources");
        PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        UnityEngine.Object.DestroyImmediate(instance);
    }

    static void AddState(AnimatorStateMachine machine, string name, Motion motion)
    {
        AnimatorState state = machine.AddState(name);
        state.motion = motion;
    }

    static AnimationClip FindClip(string token)
    {
        string[] paths = { AnimatedPath, Root + "/Clips/" + token + ".fbx" };
        for (int p = 0; p < paths.Length; p++)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(paths[p]);
            for (int i = 0; i < assets.Length; i++)
            {
                AnimationClip clip = assets[i] as AnimationClip;
                if (clip != null && clip.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0 && !clip.name.StartsWith("__preview", StringComparison.OrdinalIgnoreCase))
                {
                    return clip;
                }
            }
        }

        string[] files = Directory.GetFiles(Root, "*.fbx", SearchOption.AllDirectories);
        for (int f = 0; f < files.Length; f++)
        {
            UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(ToAssetPath(files[f]));
            for (int i = 0; i < assets.Length; i++)
            {
                AnimationClip clip = assets[i] as AnimationClip;
                if (clip != null && clip.name.IndexOf(token, StringComparison.OrdinalIgnoreCase) >= 0 && !clip.name.StartsWith("__preview", StringComparison.OrdinalIgnoreCase))
                {
                    return clip;
                }
            }
        }

        return null;
    }

    static Avatar LoadAvatar(string path)
    {
        UnityEngine.Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
        for (int i = 0; i < assets.Length; i++)
        {
            Avatar avatar = assets[i] as Avatar;
            if (avatar != null)
            {
                return avatar;
            }
        }

        return null;
    }

    static string ToAssetPath(string fullPath)
    {
        string normalized = fullPath.Replace('\\', '/');
        string data = Application.dataPath.Replace('\\', '/');
        if (normalized.StartsWith(data, StringComparison.OrdinalIgnoreCase))
        {
            return "Assets" + normalized.Substring(data.Length);
        }

        return normalized;
    }
}

public class GripV3AssetPostprocessor : AssetPostprocessor
{
    void OnPreprocessModel()
    {
        if (!ImportGripV3.IsGripV3Asset(assetPath))
        {
            return;
        }

        ModelImporter importer = assetImporter as ModelImporter;
        if (importer == null)
        {
            return;
        }

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.importAnimation = true;
        if (assetPath.Replace('\\', '/').Contains("/Clips/"))
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }
        else
        {
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        }
    }
}
