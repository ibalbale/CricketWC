using UnityEngine;

public class BroadcastFollowCamera : MonoBehaviour
{
    public Transform Ball;
    public Vector3 RestPosition = new Vector3(0.8f, 8.4f, -18.5f);
    public Vector3 LookOffset = new Vector3(0f, 0.6f, 2f);

    void LateUpdate()
    {
        Vector3 focus = Ball != null ? Ball.position : Vector3.zero;
        Vector3 desired = RestPosition + new Vector3(focus.x * 0.15f, 0f, Mathf.Clamp(focus.z * 0.12f, -1.5f, 4f));
        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-4f * Time.deltaTime));
        Vector3 lookPoint = focus + LookOffset;
        lookPoint.y = Mathf.Max(0.4f, lookPoint.y);
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(lookPoint - transform.position), 1f - Mathf.Exp(-6f * Time.deltaTime));
    }
}
