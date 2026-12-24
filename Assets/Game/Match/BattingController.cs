using UnityEngine;

public class BattingController : MonoBehaviour
{
    public BatterControl Legacy;
    public ShotDirectionController Direction;
    public CricketPlayerAttributes Attributes;
    public float ShotPower = 26f;

    public Vector3 ResolveVelocity(float timingQuality, float deliverySpeed, float lineX, float lengthZ, float contactX)
    {
        float timing = Mathf.Clamp01(timingQuality);
        float skill = Attributes != null ? Attributes.Timing / 100f : 0.7f;
        float powerSkill = Attributes != null ? Attributes.Power / 100f : 0.7f;
        float quality = Mathf.Clamp01(timing * Mathf.Lerp(0.55f, 1f, skill));
        Vector3 aim = Direction != null ? Direction.WorldDirection : Vector3.back;
        ShotIntent intent = Direction != null ? Direction.Intent : ShotIntent.Ground;
        float miss = (1f - quality) * Mathf.Lerp(18f, 6f, skill);
        aim = Quaternion.Euler(0f, Random.Range(-miss, miss), 0f) * aim;
        float pace = Mathf.Lerp(8f, ShotPower, quality) * Mathf.Lerp(0.85f, 1.1f, powerSkill);
        if (intent == ShotIntent.Defensive)
        {
            pace *= 0.42f;
        }

        float lift = intent == ShotIntent.Lofted ? Mathf.Lerp(4.5f, 9.5f, quality) : intent == ShotIntent.Defensive ? 0.45f : Mathf.Lerp(1.1f, 3.4f, quality);
        if (Mathf.Abs(contactX - lineX) > 0.55f)
        {
            aim = (aim + new Vector3(Mathf.Sign(lineX - contactX) * 0.45f, 0f, 0.1f)).normalized;
            pace *= 0.72f;
        }

        if (deliverySpeed > 24f && quality < 0.5f)
        {
            pace *= 0.8f;
        }

        if (lengthZ > 7.4f && intent == ShotIntent.Lofted)
        {
            lift += 0.6f;
        }

        return aim * pace + Vector3.up * lift;
    }
}
