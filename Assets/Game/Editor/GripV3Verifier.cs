using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class GripV3Verifier
{
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const double TimeoutSeconds = 90d;

    static double startedAt;
    public static bool Watching { get; private set; }

    public static void Run()
    {
        ImportGripV3.ConfigureAll();
        ImportGripV3.Run();
        if (!File.Exists(ScenePath))
        {
            Debug.LogError("Missing " + ScenePath);
            EditorApplication.Exit(1);
            return;
        }

        string resultPath = ResultPath();
        if (File.Exists(resultPath))
        {
            File.Delete(resultPath);
        }

        EditorSceneManager.OpenScene(ScenePath);
        startedAt = EditorApplication.timeSinceStartup;
        Watching = true;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!Watching)
        {
            return;
        }

        if (EditorApplication.isPlaying && Object.FindAnyObjectByType<GripV3SelfTest>() == null)
        {
            new GameObject("GripV3SelfTest").AddComponent<GripV3SelfTest>();
        }

        string resultPath = ResultPath();
        if (File.Exists(resultPath))
        {
            string result = File.ReadAllText(resultPath).Trim();
            Watching = false;
            EditorApplication.update -= Tick;
            Debug.Log("GRIPV3_VERIFIER " + result);
            EditorApplication.Exit(result.StartsWith("PASS") ? 0 : 1);
            return;
        }

        if (EditorApplication.timeSinceStartup - startedAt > TimeoutSeconds)
        {
            Watching = false;
            EditorApplication.update -= Tick;
            Debug.LogError("GRIPV3_VERIFIER timeout");
            EditorApplication.Exit(1);
        }
    }

    static string ResultPath()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "gripv3-selftest.txt"));
    }
}
