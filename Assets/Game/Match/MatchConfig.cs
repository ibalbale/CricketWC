using UnityEngine;

[CreateAssetMenu(menuName = "Cricket/Match Config")]
public class MatchConfig : ScriptableObject
{
    public float BoundaryRadius = 68f;
    public float ShotPower = 26f;
    public float SectorAngle = 28f;
    public float SectorOpacity = 0.5f;
    public float SectorLength = 16f;
    public float AnimationDuration = 0.38f;
    public float CelebrationDuration = 3.2f;
    public float CameraTransitionSpeed = 6f;
    public float ReplaySpeed = 0.35f;
}
