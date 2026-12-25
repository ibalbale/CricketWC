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
        SetMesh("Equipment_Gloves", batter || keeper);
        SetMesh("Equipment_Pads", batter || keeper);
        bool bakedBat = batter && GetComponent<V11BatterMotion>() != null;
        SetMesh("Equipment_Bat", bakedBat);
        SetMesh("Equipment_Helmet_Mobile", batter || (keeper && keeperHelmet));
        SetMesh("Equipment_Gloves_Mobile", batter || keeper);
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
        // Use the imported glove mesh; the old cyan cube at the waist was
        // placeholder equipment and never represented a hand or ball.
        Transform placeholder = transform.Find("KeeperGloves");
        if (placeholder != null)
        {
            placeholder.gameObject.SetActive(false);
            Destroy(placeholder.gameObject);
        }
    }
}
