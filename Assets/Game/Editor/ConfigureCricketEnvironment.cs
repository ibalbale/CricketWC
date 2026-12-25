using UnityEditor;
using UnityEngine;

public static class ConfigureCricketEnvironment
{
    static readonly string[] Models =
    {
        "Assets/Cricket/Environment/CricketVenue_Complete.fbx",
        "Assets/Cricket/Environment/CricketVenue_Mobile.fbx",
        "Assets/Cricket/Environment/CricketStadium.fbx",
        "Assets/Cricket/Environment/CricketStadium_Mobile.fbx",
        "Assets/Cricket/Environment/CricketGround.fbx",
        "Assets/Cricket/Environment/CricketPitch.fbx",
        "Assets/Cricket/Environment/CricketBoundary.fbx",
        "Assets/Cricket/Environment/CricketWicket.fbx"
    };

    public static void Run()
    {
        for (int i = 0; i < Models.Length; i++)
        {
            ModelImporter importer = AssetImporter.GetAtPath(Models[i]) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError("Missing venue model " + Models[i]);
                continue;
            }

            importer.animationType = ModelImporterAnimationType.None;
            importer.globalScale = 1f;
            importer.useFileScale = true;
            importer.SaveAndReimport();
            Debug.Log("CRICKET_VENUE_IMPORTED " + Models[i]);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("CRICKET_VENUE_CONFIG_DONE");
        if (Application.isBatchMode)
        {
            EditorApplication.Exit(0);
        }
    }
}
