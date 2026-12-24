using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class Phase1Verifier
{
    const string ScenePath = "Assets/Scenes/GreyboxPitch.unity";
    const double TimeoutSeconds = 45d;

    static double startedAt;
    static bool watching;

    public static void Run()
    {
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
        watching = true;
        EditorApplication.update += Tick;
        EditorApplication.EnterPlaymode();
    }

    static void Tick()
    {
        if (!watching)
        {
            return;
        }

        string resultPath = ResultPath();
        if (File.Exists(resultPath))
        {
            string result = File.ReadAllText(resultPath).Trim();
            watching = false;
            EditorApplication.update -= Tick;
            Debug.Log("PHASE1_VERIFIER " + result);
            EditorApplication.Exit(result.StartsWith("PASS") ? 0 : 1);
            return;
        }

        if (EditorApplication.timeSinceStartup - startedAt > TimeoutSeconds)
        {
            watching = false;
            EditorApplication.update -= Tick;
            Debug.LogError("PHASE1_VERIFIER timeout");
            EditorApplication.Exit(1);
        }
    }

    static string ResultPath()
    {
        return Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "phase1-selftest.txt"));
    }
}
