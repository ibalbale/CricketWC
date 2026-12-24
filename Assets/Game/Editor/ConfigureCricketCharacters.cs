using UnityEditor;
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

        importer.animationType = ModelImporterAnimationType.Human;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.globalScale = 1f;
        importer.useFileScale = true;
        importer.SaveAndReimport();

        GameObject model = AssetDatabase.LoadAssetAtPath<GameObject>(path);
        Animator animator = model != null ? model.GetComponent<Animator>() : null;
        bool valid = animator != null && animator.avatar != null && animator.avatar.isValid && animator.avatar.isHuman;
        Debug.Log("CRICKET_AVATAR " + path + " valid=" + valid);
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

        PrefabUtility.SaveAsPrefabAsset(instance, PrefabPath);
        Object.DestroyImmediate(instance);
    }
}
