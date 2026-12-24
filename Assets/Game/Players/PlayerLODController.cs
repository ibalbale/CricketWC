using UnityEngine;

public class PlayerLODController : MonoBehaviour
{
    public bool PreferMobile;
    public float CloseDistance = 12f;

    SkinnedMeshRenderer[] skins;

    void Awake()
    {
        skins = GetComponentsInChildren<SkinnedMeshRenderer>(true);
        PreferMobile = Application.isMobilePlatform;
    }

    void LateUpdate()
    {
        Camera camera = Camera.main;
        if (camera == null || skins == null)
        {
            return;
        }

        float distance = Vector3.Distance(camera.transform.position, transform.position);
        bool low = PreferMobile || distance > CloseDistance;
        for (int i = 0; i < skins.Length; i++)
        {
            if (skins[i] == null)
            {
                continue;
            }

            bool mobileMesh = skins[i].name.Contains("Mobile");
            if (skins[i].name.Contains("Player_") || skins[i].name.Contains("Equipment_"))
            {
                skins[i].enabled = mobileMesh == low || (!HasMobileTwin(skins[i].name) && !low);
            }
        }
    }

    bool HasMobileTwin(string name)
    {
        if (skins == null)
        {
            return false;
        }

        string twin = name.EndsWith("_Mobile") ? name.Replace("_Mobile", "") : name + "_Mobile";
        for (int i = 0; i < skins.Length; i++)
        {
            if (skins[i] != null && skins[i].name == twin)
            {
                return true;
            }
        }

        return false;
    }
}
