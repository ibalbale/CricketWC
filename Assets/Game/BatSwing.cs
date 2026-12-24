using UnityEngine;

public class BatSwing : MonoBehaviour
{
    public Transform BatVisual;
    public BoxCollider HitBox;
    public float SwingSeconds = 0.22f;

    public bool IsSwinging { get; private set; }
    public float LastSwingQuality { get; private set; }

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
        if (IsSwinging)
        {
            return;
        }

        IsSwinging = true;
        LastSwingQuality = quality;
        swingStarted = Time.time;
        swingUntil = swingStarted + Mathf.Max(0.05f, durationSeconds);
        if (HitBox != null)
        {
            HitBox.enabled = true;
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
            BatVisual.localRotation = restRotation * Quaternion.Euler(0f, Mathf.Lerp(-70f, 50f, t), 18f);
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
}
