using System;
using System.IO;
using UnityEngine;

public class GripV3SelfTest : MonoBehaviour
{
    public static bool ShouldRun()
    {
        foreach (string arg in Environment.GetCommandLineArgs())
        {
            if (string.Equals(arg, "-cricketGripV3Test", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    GameObject batter;
    Animator animator;
    Camera captureCamera;
    int frames;
    string fail;

    void Start()
    {
        try
        {
            GameObject prefab = Resources.Load<GameObject>("GripV3Batter");
            if (prefab == null)
            {
                throw new Exception("missing GripV3Batter prefab");
            }

            batter = Instantiate(prefab);
            batter.name = "GripV3Batter";
            batter.transform.position = Vector3.zero;
            batter.transform.rotation = Quaternion.identity;
            animator = batter.GetComponent<Animator>();
            if (animator == null)
            {
                animator = batter.AddComponent<Animator>();
            }

            animator.applyRootMotion = false;
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            if (animator.runtimeAnimatorController == null)
            {
                throw new Exception("missing Grip V3 controller");
            }

            SetupCamera();
            animator.Play("Idle", 0, 0f);
        }
        catch (Exception ex)
        {
            Fail(ex.Message);
        }
    }

    void LateUpdate()
    {
        if (fail != null || batter == null)
        {
            return;
        }

        frames++;
        if (frames == 20)
        {
            Capture("idle");
            CheckGrip("idle");
        }

        if (frames == 24)
        {
            animator.Play("StraightDrive", 0, 0f);
        }

        if (frames == 50)
        {
            Capture("drive");
            CheckGrip("drive");
        }

        if (frames == 54)
        {
            animator.Play("Raised", 0, 0f);
        }

        if (frames == 70)
        {
            Capture("raised");
            CaptureClose("raised_grip");
            CheckGrip("raised");
            if (fail == null)
            {
                Pass();
            }
        }
    }

    void CheckGrip(string label)
    {
        Transform bat = FindBone("BatController");
        Transform top = FindBone("TopHandGrip");
        Transform bottom = FindBone("BottomHandGrip");
        Transform left = FindBone("Hand.L");
        Transform right = FindBone("Hand.R");
        if (bat == null || left == null || right == null)
        {
            Fail(label + " missing bat or hands");
            return;
        }

        float leftDist = Vector3.Distance(left.position, top != null ? top.position : bat.position);
        float rightDist = Vector3.Distance(right.position, bottom != null ? bottom.position : bat.position);
        if (leftDist > 0.18f || rightDist > 0.18f)
        {
            Fail(label + " hands off bat L=" + leftDist.ToString("0.000") + " R=" + rightDist.ToString("0.000"));
            return;
        }

        SkinnedMeshRenderer[] skins = batter.GetComponentsInChildren<SkinnedMeshRenderer>();
        if (skins.Length == 0)
        {
            Fail(label + " no mesh");
            return;
        }

        Bounds bounds = skins[0].bounds;
        for (int i = 1; i < skins.Length; i++)
        {
            bounds.Encapsulate(skins[i].bounds);
        }

        if (bounds.size.y < 1.2f || bounds.size.y > 2.6f)
        {
            Fail(label + " height " + bounds.size.y.ToString("0.00"));
            return;
        }

        if (bounds.min.y < -0.25f || bounds.min.y > 0.35f)
        {
            Fail(label + " grounded " + bounds.min.y.ToString("0.00"));
        }
    }

    void SetupCamera()
    {
        captureCamera = Camera.main;
        if (captureCamera == null)
        {
            GameObject cameraObject = new GameObject("GripV3Camera");
            captureCamera = cameraObject.AddComponent<Camera>();
        }

        captureCamera.transform.position = new Vector3(1.6f, 1.35f, 2.4f);
        captureCamera.transform.LookAt(new Vector3(0f, 1.05f, 0f));
        captureCamera.fieldOfView = 35f;
        captureCamera.nearClipPlane = 0.05f;
        captureCamera.clearFlags = CameraClearFlags.SolidColor;
        captureCamera.backgroundColor = new Color(0.18f, 0.42f, 0.38f);
        if (FindAnyObjectByType<Light>() == null)
        {
            GameObject lightObject = new GameObject("GripV3Light");
            Light light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(42f, -30f, 0f);
        }
    }

    void Capture(string name)
    {
        CaptureTo(name, captureCamera);
    }

    void CaptureClose(string name)
    {
        Transform left = FindBone("Hand.L");
        Transform right = FindBone("Hand.R");
        Vector3 focus = left != null && right != null ? (left.position + right.position) * 0.5f : new Vector3(0f, 1.1f, 0.2f);
        Vector3 previousPos = captureCamera.transform.position;
        Quaternion previousRot = captureCamera.transform.rotation;
        float previousFov = captureCamera.fieldOfView;
        captureCamera.transform.position = focus + new Vector3(0.28f, 0.12f, 0.42f);
        captureCamera.transform.LookAt(focus);
        captureCamera.fieldOfView = 28f;
        CaptureTo(name, captureCamera);
        captureCamera.transform.position = previousPos;
        captureCamera.transform.rotation = previousRot;
        captureCamera.fieldOfView = previousFov;
    }

    static void CaptureTo(string name, Camera camera)
    {
        string dir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "gripv3"));
        Directory.CreateDirectory(dir);
        RenderTexture rt = new RenderTexture(1280, 720, 24);
        camera.targetTexture = rt;
        camera.Render();
        RenderTexture.active = rt;
        Texture2D image = new Texture2D(1280, 720, TextureFormat.RGB24, false);
        image.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
        image.Apply();
        camera.targetTexture = null;
        RenderTexture.active = null;
        File.WriteAllBytes(Path.Combine(dir, name + ".png"), image.EncodeToPNG());
        Destroy(image);
        rt.Release();
    }

    Transform FindBone(string name)
    {
        Transform[] children = batter.GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i].name == name)
            {
                return children[i];
            }
        }

        return null;
    }

    void Pass()
    {
        Write("PASS grip v3 idle drive raised");
        Debug.Log("GRIPV3_SELFTEST_PASS");
        Exit(0);
    }

    void Fail(string detail)
    {
        fail = detail;
        Write("FAIL " + detail);
        Debug.LogError("GRIPV3_SELFTEST_FAIL " + detail);
        Exit(1);
    }

    static void Exit(int code)
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.Exit(code);
#else
        Application.Quit(code);
#endif
    }

    static void Write(string text)
    {
        string path = Path.Combine(Application.dataPath, "..", "Logs", "gripv3-selftest.txt");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllText(path, text);
    }
}
