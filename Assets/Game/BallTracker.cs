using UnityEngine;

public class BallTracker : MonoBehaviour
{
    public Transform Ball;
    public Transform Shadow;
    public BallPrototypeDirector Director;

    void LateUpdate()
    {
        if (Ball == null || Shadow == null)
        {
            return;
        }

        if (Director != null && !Director.DeliveryLive && !Director.BallInPlay)
        {
            Shadow.gameObject.SetActive(false);
            return;
        }
        Vector3 position = Ball.position;
        Shadow.position = new Vector3(position.x, 0.045f, position.z);
        float height = Mathf.Max(0f, position.y);
        float size = Mathf.Lerp(0.13f, 0.08f, Mathf.Clamp01(height / 2.2f));
        Shadow.localScale = new Vector3(size, 0.012f, size);
        Shadow.gameObject.SetActive(position.y > -0.2f);
    }
}
