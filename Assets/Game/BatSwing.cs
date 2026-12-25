using UnityEngine;

public class BatSwing : MonoBehaviour
{
    public Transform BatVisual;
    public BoxCollider HitBox;
    public PlayerFigure Figure;
    public CricketPlayerAnimationController Animation;
    public float SwingSeconds = 0.38f;

    public bool IsSwinging { get; private set; }
    public float LastSwingQuality { get; private set; }
    public ShotKind LastShot { get; private set; } = ShotKind.Drive;

    float swingUntil;
    float swingStarted;
    Quaternion restRotation;
    BallPrototypeDirector director;

    void Start()
    {
        restRotation = BatVisual != null ? BatVisual.localRotation : Quaternion.identity;
        if (HitBox != null)
        {
            HitBox.enabled = false;
        }
    }

    public void Bind(BallPrototypeDirector owner)
    {
        director = owner;
    }

    public void TrySwing(float quality)
    {
        TrySwing(quality, SwingSeconds);
    }

    public void TrySwing(float quality, float durationSeconds)
    {
        TrySwing(quality, durationSeconds, LastShot);
    }

    public void TrySwing(float quality, float durationSeconds, ShotKind shot)
    {
        if (IsSwinging)
        {
            return;
        }

        IsSwinging = true;
        LastSwingQuality = quality;
        LastShot = shot;
        swingStarted = Time.time;
        swingUntil = swingStarted + Mathf.Max(0.05f, durationSeconds);
        if (HitBox != null)
        {
            HitBox.enabled = true;
        }

        if (Figure != null)
        {
            Figure.PlayShot(shot, durationSeconds);
        }

        if (Animation != null)
        {
            Animation.Play("shot", durationSeconds);
        }
    }

    void Update()
    {
        if (!IsSwinging)
        {
            return;
        }

        float duration = Mathf.Max(0.05f, swingUntil - swingStarted);
        float t = 1f - Mathf.Clamp01((swingUntil - Time.time) / duration);
        if (BatVisual != null)
        {
            BatVisual.localRotation = restRotation * SwingPose(LastShot, t);
        }

        if (Time.time >= swingUntil)
        {
            IsSwinging = false;
            if (HitBox != null)
            {
                HitBox.enabled = false;
            }

            if (BatVisual != null)
            {
                BatVisual.localRotation = restRotation;
            }
        }
    }

    public void NotifyTrigger(Collider other)
    {
        CricketBall ball = other.GetComponent<CricketBall>();
        if (ball == null || director == null || !IsSwinging)
        {
            return;
        }

        director.NotifyBatContact(ball, LastSwingQuality);
    }

    static Quaternion SwingPose(ShotKind shot, float t)
    {
        switch (shot)
        {
            case ShotKind.Defend:
                return Quaternion.Euler(Mathf.Lerp(-8f, 12f, t), Mathf.Lerp(-18f, 8f, t), 8f);
            case ShotKind.Pull:
                return Quaternion.Euler(0f, Mathf.Lerp(-20f, 95f, t), 28f);
            case ShotKind.Cut:
                return Quaternion.Euler(0f, Mathf.Lerp(-95f, -10f, t), 22f);
            default:
                return Quaternion.Euler(0f, Mathf.Lerp(-70f, 50f, t), 18f);
        }
    }
}
