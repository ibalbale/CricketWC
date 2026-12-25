using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static class ConfigureCricketCharacters
{
    const string PcPath = "Assets/Cricket/Characters/Models/CricketBatsman.fbx";
    const string MobilePath = "Assets/Cricket/Characters/Models/CricketBatsman_Mobile.fbx";
    const string PrefabPath = "Assets/Resources/CricketPlayer.prefab";

    [MenuItem("Cricket/Configure Player Models")]
    public static void Run()
    {
        Configure(PcPath);
        Configure(MobilePath);
        BuildAnimations();
        BuildPrefab();
        AssetDatabase.SaveAssets();
        Debug.Log("CRICKET_CHARACTER_CONFIG_DONE");
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(0);
        }
    }

    static void Configure(string path)
    {
        ModelImporter importer = AssetImporter.GetAtPath(path) as ModelImporter;
        if (importer == null)
        {
            Debug.LogError("Missing model " + path);
            return;
        }

        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.SaveAndReimport();

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Animator animator = model != null ? model.GetComponent<Animator>() : null;
        bool valid = animator != null && animator.avatar != null && animator.avatar.isValid && !animator.avatar.isHuman;
        Debug.Log("CRICKET_AVATAR " + path + " generic=" + valid);
    }

    static void BuildPrefab()
    {
        GameObject source = AssetDatabase.LoadAssetAtPath<GameObject>(PcPath);
        if (source == null)
        {
            Debug.LogError("Cannot build prefab without " + PcPath);
            return;
        }

        GameObject instance = Object.Instantiate(source);
        instance.name = "CricketPlayer";
        if (instance.GetComponent<Animator>() == null)
        {
            instance.AddComponent<Animator>();
        }

        if (instance.GetComponent<CricketPlayerController>() == null)
        {
            instance.AddComponent<CricketPlayerController>();
        }

        Animator animator = instance.GetComponent<Animator>();
        RuntimeAnimatorController controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>("Assets/Cricket/Characters/Prefabs/CricketPlayer.controller");
        if (animator != null && controller != null)
        {
            animator.runtimeAnimatorController = controller;
        }

        PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        Object.DestroyImmediate(instance);
    }

    static void BuildAnimations()
    {
        Directory.CreateDirectory("Assets/Cricket/Characters/Prefabs");
        AssetDatabase.DeleteAsset("Assets/Cricket/Characters/Prefabs/CricketPlayer.controller");
        AssetDatabase.DeleteAsset("Assets/Cricket/Characters/Prefabs/Stance.anim");
        AssetDatabase.DeleteAsset("Assets/Cricket/Characters/Prefabs/Walk.anim");
        AssetDatabase.DeleteAsset("Assets/Cricket/Characters/Prefabs/Drive.anim");
        AssetDatabase.DeleteAsset("Assets/Cricket/Characters/Prefabs/Celebrate.anim");
        AnimationClip stance = MakeClip("Stance", 1.2f, true, 4f, 8f);
        AnimationClip walk = MakeClip("Walk", 0.8f, true, 18f, 22f);
        AnimationClip drive = MakeClip("Drive", 0.42f, false, 35f, 48f);
        AnimationClip celebrate = MakeClip("Celebrate", 1.1f, false, -20f, 55f);
        SaveClip(stance, "Assets/Cricket/Characters/Prefabs/Stance.anim");
        SaveClip(walk, "Assets/Cricket/Characters/Prefabs/Walk.anim");
        SaveClip(drive, "Assets/Cricket/Characters/Prefabs/Drive.anim");
        SaveClip(celebrate, "Assets/Cricket/Characters/Prefabs/Celebrate.anim");

        UnityEditor.Animations.AnimatorController controller = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPath("Assets/Cricket/Characters/Prefabs/CricketPlayer.controller");
        controller.AddParameter("Move", AnimatorControllerParameterType.Float);
        controller.AddParameter("Shot", AnimatorControllerParameterType.Trigger);
        controller.AddParameter("Celebrate", AnimatorControllerParameterType.Trigger);
        UnityEditor.Animations.AnimatorStateMachine machine = controller.layers[0].stateMachine;
        UnityEditor.Animations.AnimatorState stanceState = machine.AddState("Stance");
        stanceState.motion = stance;
        machine.defaultState = stanceState;
        UnityEditor.Animations.AnimatorState walkState = machine.AddState("Walk");
        walkState.motion = walk;
        UnityEditor.Animations.AnimatorState driveState = machine.AddState("Drive");
        driveState.motion = drive;
        UnityEditor.Animations.AnimatorState celebrateState = machine.AddState("Celebrate");
        celebrateState.motion = celebrate;
        machine.AddAnyStateTransition(driveState).AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Shot");
        machine.AddAnyStateTransition(celebrateState).AddCondition(UnityEditor.Animations.AnimatorConditionMode.If, 0f, "Celebrate");
        Debug.Log("CRICKET_ANIMATION_CLIPS_READY");
    }

    static AnimationClip MakeClip(string name, float length, bool loop, float spine, float arm)
    {
        AnimationClip clip = new AnimationClip { name = name, frameRate = 30f };
        clip.wrapMode = loop ? WrapMode.Loop : WrapMode.Once;
        SetCurve(clip, "Batsman_Rig/Hips/Spine", "localEulerAnglesRaw.x", 0f, spine, length);
        SetCurve(clip, "Batsman_Rig/Hips/Spine/Chest/UpperChest/Shoulder.R/UpperArm.R", "localEulerAnglesRaw.x", 8f, arm, length);
        SetCurve(clip, "Batsman_Rig/Hips/Spine/Chest/UpperChest/Shoulder.L/UpperArm.L", "localEulerAnglesRaw.x", 8f, arm * 0.7f, length);
        AnimationClipSettings settings = AnimationUtility.GetAnimationClipSettings(clip);
        settings.loopTime = loop;
        AnimationUtility.SetAnimationClipSettings(clip, settings);
        return clip;
    }

    static void SetCurve(AnimationClip clip, string path, string property, float from, float to, float length)
    {
        AnimationCurve curve = AnimationCurve.EaseInOut(0f, from, length, to);
        clip.SetCurve(path, typeof(Transform), property, curve);
    }

    static void SaveClip(AnimationClip clip, string path)
    {
        AssetDatabase.CreateAsset(clip, path);
    }
}
