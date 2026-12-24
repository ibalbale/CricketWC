using UnityEngine;

public class PlayerLODController : MonoBehaviour
{
    public bool PreferMobile;
    public float CloseDistance = 18f;

    SkinnedMeshRenderer[] skins;

    void Awake()
    {
        skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        PreferMobile = Application.isMobilePlatform;
        ShowAllPlayableMeshes();
    }

    void LateUpdate()
    {
        if (skins == null)
        {
            return;
        }

        Camera camera = Camera.main;
        float distance = camera != null ? Vector3.Distance(camera.transform.position, transform.position) : 0f;
        bool low = PreferMobile || distance > CloseDistance;
        bool hasMobile = HasAnyMobile();
        for (int i = 0; i < skins.Length; i++)
        {
            if (skins[i] == null)
            {
                continue;
            }

            if (!skins[i].gameObject.activeSelf)
            {
                continue;
            }

            bool mobileMesh = skins[i].name.Contains("Mobile");
            if (!hasMobile)
            {
                skins[i].enabled = true;
                continue;
            }

            skins[i].enabled = mobileMesh == low;
        }
    }

    public void ShowAllPlayableMeshes()
    {
        if (skins == null)
        {
            skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        }

        for (int i = 0; i < skins.Length; i++)
        {
            if (skins[i] != null && skins[i].gameObject.activeSelf)
            {
                skins[i].enabled = true;
            }
        }
    }

    bool HasAnyMobile()
    {
        if (skins == null)
        {
            return false;
        }

        for (int i = 0; i < skins.Length; i++)
        {
            if (skins[i] != null && skins[i].name.Contains("Mobile"))
            {
                return true;
            }
        }

        return false;
    }
}
