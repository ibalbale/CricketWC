using UnityEngine;

public class PlayerCelebrationController : MonoBehaviour
{
    public CricketPlayerAnimationController Animation;
    public Transform[] Fielders;
    public Transform Bowler;
    public float Duration = 3.2f;

    float until;
    bool active;

    public bool Busy => active && Time.time < until;

    public void CelebrateWicket()
    {
        active = true;
        until = Time.time + Duration;
        if (Animation != null)
        {
            Animation.Play("disappointed", Duration);
        }

        if (Fielders != null)
        {
            for (int i = 0; i < Mathf.Min(3, Fielders.Length); i++)
            {
                if (Fielders[i] == null) continue;
                var fielder = Fielders[i].GetComponentInChildren<CricketPlayerAnimationController>();
                if (fielder != null) fielder.Play("celebrate", Duration);
            }
        }

        if (Bowler != null)
        {
            CricketPlayerAnimationController bowlerAnim = Bowler.GetComponentInChildren<CricketPlayerAnimationController>();
            if (bowlerAnim != null)
            {
                bowlerAnim.Play("celebrate", Duration);
            }
        }
    }

    public void AcknowledgeBoundary()
    {
        if (Animation != null)
        {
            Animation.Play("celebrate", 1.4f);
        }
    }

    void Update()
    {
        if (!active || Fielders == null || Bowler == null)
        {
            return;
        }

        // Celebrate at the fielding location; recovery then walks back.
        if (Time.time >= until)
        {
            active = false;
        }
    }
}
