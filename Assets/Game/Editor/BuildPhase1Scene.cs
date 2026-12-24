using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class BuildPhase1Scene
{
    const string ScenePath = "Assets/Scenes/GreyboxPitch.unity";

    public static void Build()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        GameObject bootstrap = new GameObject("GreyboxBootstrap");
        bootstrap.AddComponent<GreyboxBootstrap>();
        EditorSceneManager.SaveScene(scene, ScenePath);

        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(ScenePath, true),
            new EditorBuildSettingsScene("Assets/Scenes/SampleScene.unity", false)
        };

        AssetDatabase.SaveAssets();
        Debug.Log("Saved " + ScenePath);
        EditorApplication.Exit(0);
    }
}
