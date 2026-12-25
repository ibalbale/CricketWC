using UnityEngine;

public enum CricketRole
{
    Batter,
    Bowler,
    Fielder,
    Keeper
}

public class CricketPlayerEquipmentManager : MonoBehaviour
{
    public CricketRole Role = CricketRole.Fielder;
    public bool KeeperHelmet;

    public void Apply(CricketRole role, bool keeperHelmet = false)
    {
        Role = role;
        KeeperHelmet = keeperHelmet;
        bool batter = role == CricketRole.Batter;
        bool keeper = role == CricketRole.Keeper;
        SetMesh("Equipment_Helmet", batter || (keeper && keeperHelmet));
        SetMesh("Equipment_Gloves", batter);
        SetMesh("Equipment_Pads", batter || keeper);
        bool bakedBat = batter && GetComponent<V11BatterMotion>() != null;
        SetMesh("Equipment_Bat", bakedBat);
        SetMesh("Equipment_Helmet_Mobile", batter || (keeper && keeperHelmet));
        SetMesh("Equipment_Gloves_Mobile", batter);
        SetMesh("Equipment_Pads_Mobile", batter || keeper);
        SetMesh("Equipment_Bat_Mobile", bakedBat);
        EnsureKeeperGear(keeper);
    }

    void SetMesh(string name, bool enabled)
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i].name == name)
            {
                Renderer renderer = children[i].GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.enabled = enabled;
                }

                children[i].gameObject.SetActive(enabled);
            }
        }
    }

    void EnsureKeeperGear(bool keeper)
    {
        Transform existing = transform.Find("KeeperGloves");
        if (!keeper)
        {
            if (existing != null)
            {
                existing.gameObject.SetActive(false);
            }

            return;
        }

        if (existing != null)
        {
            existing.gameObject.SetActive(true);
            return;
        }

        GameObject gloves = GameObject.CreatePrimitive(PrimitiveType.Cube);
        gloves.name = "KeeperGloves";
        gloves.transform.SetParent(transform, false);
        gloves.transform.localPosition = new Vector3(0.22f, 0.95f, 0.12f);
        gloves.transform.localScale = new Vector3(0.16f, 0.08f, 0.18f);
        Collider collider = gloves.GetComponent<Collider>();
        if (collider != null)
        {
            Destroy(collider);
        }
    }
}
