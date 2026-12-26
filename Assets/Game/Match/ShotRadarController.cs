using UnityEngine;

[DefaultExecutionOrder(400)]
public class ShotRadarController : MonoBehaviour
{
    public Transform Batter;
    public ShotDirectionController Direction;
    public float SectorAngle = 28f;
    public float SectorOpacity = 0.5f;
    public float SectorLength = 9f;
    public float RotateSpeed = 10f;

    MeshFilter filter;
    MeshRenderer meshRenderer;
    Mesh mesh;
    float shownYaw = 180f;
    bool visible = true;

    public void Build()
    {
        mesh = new Mesh { name = "ShotRadar" };
        filter = gameObject.AddComponent<MeshFilter>();
        meshRenderer = gameObject.AddComponent<MeshRenderer>();
        filter.sharedMesh = mesh;
        Shader shader = Resources.Load<Shader>("ShotRadar");
        if (shader == null)
        {
            shader = Shader.Find("Sprites/Default");
        }

        Material material = new Material(shader);
        material.color = new Color(0.95f, 0.82f, 0.2f, SectorOpacity);
        material.renderQueue = 3000;
        if (material.HasProperty("_Surface"))
        {
            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetInt("_ZWrite", 0);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        }

        meshRenderer.sharedMaterial = material;
        SectorOpacity = 0.5f;
        meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        RebuildMesh();
    }

    public void Hide()
    {
        visible = false;
        if (meshRenderer != null)
        {
            meshRenderer.enabled = false;
        }
    }

    public void Show()
    {
        visible = true;
        if (meshRenderer != null)
        {
            meshRenderer.enabled = true;
        }
    }

    void LateUpdate()
    {
        if (!visible || Batter == null || Direction == null || meshRenderer == null)
        {
            return;
        }

        shownYaw = Mathf.MoveTowardsAngle(shownYaw, Direction.YawDegrees, 540f * Time.deltaTime);
        transform.position = new Vector3(Batter.position.x, 0.055f, Batter.position.z);
        transform.rotation = Quaternion.Euler(0f, shownYaw, 0f);
        Color color = IntentColor(Direction.Intent);
        color.a = SectorOpacity;
        Material material = meshRenderer.sharedMaterial;
        material.color = color;
        if (material.HasProperty("_BaseColor"))
        {
            material.SetColor("_BaseColor", color);
        }
    }

    void OnDestroy()
    {
        if (meshRenderer != null) Destroy(meshRenderer.sharedMaterial);
        if (mesh != null) Destroy(mesh);
    }

    void RebuildMesh()
    {
        if (mesh == null)
        {
            return;
        }

        int steps = 12;
        Vector3[] vertices = new Vector3[steps + 2];
        int[] triangles = new int[steps * 3];
        vertices[0] = Vector3.zero;
        float half = SectorAngle * 0.5f * Mathf.Deg2Rad;
        for (int i = 0; i <= steps; i++)
        {
            float t = Mathf.Lerp(-half, half, i / (float)steps);
            vertices[i + 1] = new Vector3(Mathf.Sin(t) * SectorLength, 0f, Mathf.Cos(t) * SectorLength);
        }

        for (int i = 0; i < steps; i++)
        {
            triangles[i * 3] = 0;
            triangles[i * 3 + 1] = i + 1;
            triangles[i * 3 + 2] = i + 2;
        }

        mesh.Clear();
        mesh.vertices = vertices;
        mesh.triangles = triangles;
        mesh.RecalculateNormals();
        mesh.RecalculateBounds();
    }

    static Color IntentColor(ShotIntent intent)
    {
        switch (intent)
        {
            case ShotIntent.Defensive:
                return new Color(0.35f, 0.7f, 1f, 0.5f);
            case ShotIntent.Lofted:
                return new Color(1f, 0.45f, 0.2f, 0.5f);
            default:
                return new Color(0.95f, 0.82f, 0.2f, 0.5f);
        }
    }
}
