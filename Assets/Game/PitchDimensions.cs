using UnityEngine;

/// <summary>
/// Regulation cricket measures used by the greybox prototype.
/// </summary>
public static class PitchDimensions
{
    public const float Length = 20.12f;
    public const float Width = 3.05f;
    public const float HalfLength = Length * 0.5f;
    public const float StumpHeight = 0.711f;
    public const float StumpWidth = 0.2286f;
    public const float StumpRadius = 0.0175f;
    public const float BallRadius = 0.036f;
    public const float PoppingCrease = 1.22f;
    public const float ReturnCrease = 1.32f;
    public const float OutfieldRadius = 55f;

    public static Vector3 BatterStumps => new Vector3(0f, 0f, HalfLength);
    public static Vector3 BowlerStumps => new Vector3(0f, 0f, -HalfLength);
    public static Vector3 BatterCrease => new Vector3(0f, 0f, HalfLength - PoppingCrease);
    public static Vector3 BowlerRelease => new Vector3(0.15f, 2.15f, -HalfLength + 0.4f);
}
