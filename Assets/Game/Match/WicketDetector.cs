using UnityEngine;

public class WicketDetector : MonoBehaviour
{
    public StumpWicket Wicket;
    public BallPrototypeDirector Director;

    public void Bind(StumpWicket wicket, BallPrototypeDirector director)
    {
        Wicket = wicket;
        Director = director;
        if (Wicket != null)
        {
            Wicket.Director = director;
        }
    }

    public bool WouldBeBowled(CricketBall ball)
    {
        return ball != null && !ball.WasHit && Director != null && !Director.NoBall;
    }
}
