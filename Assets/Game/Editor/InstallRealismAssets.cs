#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

public sealed class InstallRealismAssets : AssetPostprocessor
{
    static readonly string[] Names = {
        "CricketBatsman_V11_Gameplay.fbx", "CricketBowlerFielder_Animated.fbx",
        "CricketPlayer.fbx", "CricketVenue_Complete.fbx", "CricketVenue_Mobile.fbx"
    };
    static readonly string[] Targets = {
        "Assets/Resources/GripV11/CricketBatsman_V11_Gameplay.fbx",
        "Assets/Resources/Athletes/CricketBowlerFielder_Animated.fbx",
        "Assets/Resources/CricketPlayer.fbx",
        "Assets/Resources/CricketVenue_Complete.fbx",
        "Assets/Resources/CricketVenue_Mobile.fbx"
    };

    [MenuItem("Cricket/Install Realism Over Asset Pack")]
    public static void Install()
    {
        string dir = EditorUtility.OpenFolderPanel("Select extracted RealismOverAssets folder", "", "");
        if (string.IsNullOrEmpty(dir)) return;
        for (int i=0;i<Names.Length;i++)
            if (!File.Exists(Path.Combine(dir,Names[i])))
            { EditorUtility.DisplayDialog("Asset missing", Names[i]+" is required in the selected folder. No files copied.", "OK"); return; }
        for (int i=0;i<Names.Length;i++)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Targets[i]));
            string source = Path.Combine(dir, Names[i]);
            // Preserve a user's already approved V11 FBX, including any
            // changes, rather than silently replacing it.
            if (i == 0 && File.Exists(Targets[i]) && !File.ReadAllBytes(Targets[i]).SequenceEqual(File.ReadAllBytes(source)))
            {
                Debug.LogWarning("Existing V11 asset preserved. Review manually if it differs from the approved bake.");
                continue;
            }
            if (Path.GetFullPath(source) != Path.GetFullPath(Targets[i])) File.Copy(source,Targets[i],true);
        }
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        foreach (string target in Targets) AssetDatabase.ImportAsset(target,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);
        var clips = AssetDatabase.LoadAllAssetsAtPath(Targets[1]).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
        bool ready = clips.Any(c=>c.name.EndsWith("Right_Arm_Medium_Pace")) && clips.Any(c=>c.name.EndsWith("Overarm_Throw"));
        EditorUtility.DisplayDialog("Realism asset import",ready ? "Role clips imported: "+clips.Length+". Run the one-over acceptance checklist." : "Required role animation names not found. Inspect the FBX import before playing.", "OK");
    }

    void OnPreprocessModel()
    {
        if (assetPath != Targets[1] && assetPath != Targets[2]) return;
        var importer = (ModelImporter)assetImporter;
        importer.animationType = ModelImporterAnimationType.Generic;
        importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        importer.importAnimation = assetPath == Targets[1];
        importer.optimizeGameObjects = false;
        importer.animationCompression = ModelImporterAnimationCompression.Off;
        importer.globalScale = 1;
        importer.useFileScale = true;
    }
    void OnPostprocessMaterial(Material material)
    {
        if (!Targets.Skip(1).Contains(assetPath)) return;
        Shader shader = Shader.Find("Universal Render Pipeline/Lit");
        if (shader == null || material.shader == shader) return;
        Color color = material.color; Texture texture = material.mainTexture;
        material.shader = shader;
        material.SetColor("_BaseColor",color);
        if (texture != null) material.SetTexture("_BaseMap",texture);
    }
}
#endif
