using UnityEngine;

public class CricketPlayerController : MonoBehaviour
{
    public CricketRole Role = CricketRole.Fielder;
    public CricketPlayerEquipmentManager Equipment;
    public CricketPlayerAnimationController Animation;
    public CricketPlayerCustomizationManager Customization;
    public CricketPlayerAttributes Attributes;
    public BatGripController Grip;
    public BattingIKController Ik;
    public PlayerLODController Lod;

    public void Configure(CricketRole role, CatalogPlayer player, int number, Color primary, Color secondary)
    {
        Role = role;
        if (Attributes == null)
        {
            Attributes = gameObject.AddComponent<CricketPlayerAttributes>();
        }

        Attributes.Apply(player, number);
        if (Equipment == null)
        {
            Equipment = gameObject.AddComponent<CricketPlayerEquipmentManager>();
        }

        Equipment.Apply(role, role == CricketRole.Keeper);
        if (Customization == null)
        {
            Customization = gameObject.AddComponent<CricketPlayerCustomizationManager>();
        }

        Color skin = player != null && player.appearance != null ? PlayerCatalog.SkinColor(player.appearance.skinTone) : new Color(0.72f, 0.52f, 0.38f);
        string surname = player != null ? player.familyName.ToUpperInvariant() : "PLAYER";
        Customization.Apply(primary, secondary, skin, surname, number);
        if (Animation == null)
        {
            Animation = gameObject.AddComponent<CricketPlayerAnimationController>();
        }

        Animation.Play(role == CricketRole.Batter ? "stance" : "idle", 0.2f);
        if (Lod == null)
        {
            Lod = gameObject.AddComponent<PlayerLODController>();
        }

        SnapToGround();
        if (GetComponent<CricketPlayerGrounding>() == null)
        {
            gameObject.AddComponent<CricketPlayerGrounding>();
        }
    }

    public void SnapToGround()
    {
        Vector3 position = transform.position;
        position.y = 0f;
        transform.position = position;
        if (transform.parent != null)
        {
            Vector3 parent = transform.parent.position;
            parent.y = 0f;
            transform.parent.position = parent;
            transform.localPosition = new Vector3(transform.localPosition.x, 0f, transform.localPosition.z);
        }
    }
}
