using UnityEngine;

public class BroadcastFollowCamera : MonoBehaviour
{
    public Transform Ball;
    public Vector3 RestPosition = new Vector3(2.4f, 3.6f, -11.8f);
    public Vector3 LookPoint = new Vector3(-0.15f, 0.9f, 7.4f);

    void LateUpdate()
    {
        Vector3 focus = Ball != null ? Ball.position : LookPoint;
        Vector3 desired = RestPosition + new Vector3(focus.x * 0.08f, 0f, Mathf.Clamp((focus.z + 8f) * 0.04f, -0.6f, 1.2f));
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-5f * Time.deltaTime));

        Vector3 lookPoint = Vector3.Lerp(LookPoint, focus + new Vector3(0f, 0.35f, 0.4f), 0.28f);
        lookPoint.y = Mathf.Max(0.55f, lookPoint.y);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookPoint - transform.position), 1f - Mathf.Exp(-7f * Time.deltaTime));
    }
}
