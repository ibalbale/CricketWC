using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

public static class V11ImportVerifier
{
    const string Target = "Assets/Resources/GripV11/CricketBatsman_V11_Gameplay.fbx";

    public static void Run()
    {
        string resultPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "v11-import-result.txt"));
        Directory.CreateDirectory(Path.GetDirectoryName(resultPath));
        StringBuilder log = new StringBuilder();
        try
        {
            AssetDatabase.ImportAsset(Target, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
            ModelImporter importer = AssetImporter.GetAtPath(Target) as ModelImporter;
            log.AppendLine("importer=" + (importer != null));
            if (importer != null)
            {
                log.AppendLine("animationType=" + importer.animationType);
                log.AppendLine("compression=" + importer.animationCompression);
                log.AppendLine("optimize=" + importer.optimizeGameObjects);
            }

            AnimationClip[] clips = AssetDatabase.LoadAllAssetsAtPath(Target).OfType<AnimationClip>()
                .Where(clip => !clip.name.StartsWith("__preview__")).ToArray();
            log.AppendLine("clips=" + clips.Length);

            string[] required =
            {
                "Batting_Ready_V11", "Batting_Lowered_Approved", "V11_Forward_Defensive", "V11_Straight_Drive",
                "V11_Cover_Drive", "V11_On_Drive", "V11_Square_Cut", "V11_Late_Cut", "V11_Pull_Shot", "V11_Hook_Shot",
                "V11_Sweep_Shot", "V11_Leg_Glance", "V11_Lofted_Straight_Drive", "V11_Lofted_Cover_Drive",
                "V11_Walk_With_Bat", "V11_Run_Between_Wickets", "V11_Wicket_Disappointed", "V11_Boundary_Celebration"
            };
            int missing = 0;
            foreach (string name in required)
            {
                if (FindClip(clips, name) == null)
                {
                    missing++;
                    log.AppendLine("MISSING_CLIP " + name);
                }
            }

            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Target);
            GameObject resource = Resources.Load<GameObject>("GripV11/CricketBatsman_V11_Gameplay");
            log.AppendLine("prefab=" + (prefab != null) + " resource=" + (resource != null));
            if (prefab == null)
            {
                File.WriteAllText(resultPath, log.ToString());
                EditorApplication.Exit(1);
                return;
            }

            GameObject instance = Object.Instantiate(prefab);
            Transform[] bones = instance.GetComponentsInChildren<Transform>(true);
            int boneCount = 0;
            foreach (Transform bone in bones)
            {
                if (bone.GetComponent<Renderer>() == null && bone.name != instance.name)
                {
                    boneCount++;
                }
            }

            log.AppendLine("transforms=" + bones.Length + " nonMesh=" + boneCount);
            bool bat = Find(bones, "BatController") != null;
            bool handR = Find(bones, "Hand.R") != null;
            bool handL = Find(bones, "Hand.L") != null;
            log.AppendLine("bat=" + bat + " handR=" + handR + " handL=" + handL);

            string[] twoHanded =
            {
                "Batting_Ready_V11", "Batting_Lowered_Approved", "V11_Forward_Defensive", "V11_Straight_Drive",
                "V11_Cover_Drive", "V11_On_Drive", "V11_Square_Cut", "V11_Late_Cut", "V11_Pull_Shot", "V11_Hook_Shot",
                "V11_Sweep_Shot", "V11_Leg_Glance", "V11_Lofted_Straight_Drive", "V11_Lofted_Cover_Drive"
            };
            float worstGap = 0f;
            foreach (string name in twoHanded)
            {
                AnimationClip clip = FindClip(clips, name);
                if (clip == null)
                {
                    continue;
                }

                float maxGapDelta = 0f;
                float startGap = 0f;
                for (int step = 0; step <= 4; step++)
                {
                    clip.SampleAnimation(instance, clip.length * step / 4f);
                    bones = instance.GetComponentsInChildren<Transform>(true);
                    float gap = Vector3.Distance(Find(bones, "Hand.R").position, Find(bones, "Hand.L").position);
                    if (step == 0)
                    {
                        startGap = gap;
                    }

                    maxGapDelta = Mathf.Max(maxGapDelta, Mathf.Abs(gap - startGap));
                }

                worstGap = Mathf.Max(worstGap, maxGapDelta);
                log.AppendLine("grip " + name + " startGap=" + startGap.ToString("F4") + " maxDelta=" + maxGapDelta.ToString("F4"));
            }

            Object.DestroyImmediate(instance);
            bool pass = missing == 0 && clips.Length >= 18 && bat && handR && handL && resource != null && worstGap < 0.08f;
            log.AppendLine("worstGapDelta=" + worstGap.ToString("F4"));
            log.AppendLine(pass ? "PASS" : "FAIL");
            File.WriteAllText(resultPath, log.ToString());
            EditorApplication.Exit(pass ? 0 : 1);
        }
        catch (System.Exception ex)
        {
            log.AppendLine(ex.ToString());
            File.WriteAllText(resultPath, log.ToString());
            EditorApplication.Exit(1);
        }
    }

    static AnimationClip FindClip(AnimationClip[] clips, string name)
    {
        return clips.FirstOrDefault(clip => clip.name == name || clip.name.EndsWith("|" + name));
    }

    static Transform Find(Transform[] bones, string name)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] != null && bones[i].name == name)
            {
                return bones[i];
            }
        }

        return null;
    }
}
