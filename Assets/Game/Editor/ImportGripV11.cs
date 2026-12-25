#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed class ImportGripV11 : AssetPostprocessor
{
    const string Target = "Assets/Resources/GripV11/CricketBatsman_V11_Gameplay.fbx";

    [MenuItem("Cricket/Install Approved V11 Batsman")]
    public static void Install()
    {
        string source = EditorUtility.OpenFilePanel("Select CricketBatsman_V11_Gameplay.fbx", "", "fbx");
        if (string.IsNullOrEmpty(source)) return;
        if (Path.GetFileName(source) != Path.GetFileName(Target))
        {
            EditorUtility.DisplayDialog("Incorrect FBX", "Choose CricketBatsman_V11_Gameplay.fbx (the animated V11 asset).", "OK");
            return;
        }
        Directory.CreateDirectory(Path.GetDirectoryName(Target));
        if (Path.GetFullPath(source) != Path.GetFullPath(Target)) File.Copy(source, Target, true);
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        AssetDatabase.ImportAsset(Target, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var clips = AssetDatabase.LoadAllAssetsAtPath(Target).OfType<AnimationClip>()
            .Where(c => !c.name.StartsWith("__preview__")).ToArray();
        bool ready = clips.Any(c => c.name.EndsWith("Batting_Ready_V11")) &&
                     clips.Any(c => c.name.EndsWith("V11_Straight_Drive"));
        EditorUtility.DisplayDialog("V11 import",
            ready ? $"Imported {clips.Length} clips. Play the match to inspect the V11 batter."
                  : $"Expected V11 clips were not found ({clips.Length} imported). See the Console and verify the file.", "OK");
    }

    void OnPostprocessMaterial(Material material)
    {
        if (assetPath != Target) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null || material.shader == shader) return;
        Color color = material.color;
        Texture texture = material.mainTexture;
        material.shader = shader;
        material.SetColor("_BaseColor", color);
        if (texture != null) material.SetTexture("_BaseMap", texture);
    }

    void OnPreprocessModel()
    {
        if (assetPath != Target) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = true;
        importer.optimizeGameObjects = false;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.globalScale = 1f;
        importer.useFileScale = true;
    }
}
#endif
