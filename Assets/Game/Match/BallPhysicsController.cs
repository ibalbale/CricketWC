using UnityEngine;

public class BallPhysicsController : MonoBehaviour
{
    public CricketBall Ball;
    public float GrassDrag = 0.978f;

    void Awake()
    {
        if (Ball == null)
        {
            Ball = GetComponent<CricketBall>();
        }
    }

    public void Strike(Vector3 velocity)
    {
        if (Ball != null)
        {
            Ball.Strike(velocity);
        }
    }
}
