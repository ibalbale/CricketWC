using UnityEngine;

public class BattingController : MonoBehaviour
{
    public BatterControl Legacy;
    public ShotDirectionController Direction;
    public CricketPlayerAttributes Attributes;
    public float ShotPower = 36f;

    public Vector3 ResolveVelocity(float timingQuality, float deliverySpeed, float lineX, float lengthZ, float contactX)
    {
        return ResolveVelocity(timingQuality, deliverySpeed, lineX, lengthZ, contactX,
            Direction != null ? Direction.WorldDirection : Vector3.back,
            Direction != null ? Direction.Intent : ShotIntent.Ground);
    }

    public Vector3 ResolveVelocity(float timingQuality, float deliverySpeed, float lineX, float lengthZ, float contactX, Vector3 aim, ShotIntent intent, ShotDirection direction = ShotDirection.StraightDrive, float contactHeight = .75f, float batSpeed = 0f)
    {
        float timing = Mathf.Clamp01(timingQuality);
        float skill = Attributes != null ? Attributes.Timing / 100f : 0.7f;
        float powerSkill = Attributes != null ? Attributes.Power / 100f : 0.7f;
        float quality = Mathf.Clamp01(timing * Mathf.Lerp(0.8f, 1f, skill));
        // Delivery length and contact height influence shot suitability.
        bool shortBall = lengthZ < 3.0f || contactHeight > 1.05f;
        bool fullBall = lengthZ > 6.1f || contactHeight < .45f;
        bool horizontal = direction == ShotDirection.PullShot || direction == ShotDirection.SquareCut ||
            direction == ShotDirection.LateCut;
        bool drive = direction == ShotDirection.StraightDrive || direction == ShotDirection.OnDrive ||
            direction == ShotDirection.CoverDrive || direction == ShotDirection.ExtraCoverDrive;
        if (intent != ShotIntent.Defensive)
        {
            if (horizontal && fullBall) quality *= .58f;
            if (drive && shortBall) quality *= .70f;
            if (direction == ShotDirection.LegGlance && contactHeight > 1.2f) quality *= .70f;
        }
        aim = new Vector3(aim.x, 0f, aim.z).normalized;
        if (aim.sqrMagnitude < 0.01f) aim = Vector3.back;
        float miss = (1f - quality) * Mathf.Lerp(18f, 6f, skill);
        aim = Quaternion.Euler(0f, Random.Range(-miss, miss), 0f) * aim;
        float measuredPower = batSpeed > .2f ? Mathf.Clamp(batSpeed * 1.25f + deliverySpeed * .38f, 15f, ShotPower * 1.22f) : ShotPower;
        float pace = Mathf.Lerp(6f, measuredPower, quality) * Mathf.Lerp(0.85f, 1.1f, powerSkill);
        if (direction == ShotDirection.LateCut || direction == ShotDirection.LegGlance) pace *= .83f;
        if (intent == ShotIntent.Defensive)
        {
            pace *= 0.28f;
        }

        float lift = intent == ShotIntent.Lofted ? Mathf.Lerp(4f, 23f, quality) : intent == ShotIntent.Defensive ? 0.25f : Mathf.Lerp(.12f, .95f, quality);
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
