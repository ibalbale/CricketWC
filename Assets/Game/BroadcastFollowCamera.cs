using UnityEngine;

// A delivery camera with a stable batting sightline, followed by an
// elevated fielding camera composing the ball and primary fielder.
[DefaultExecutionOrder(410)]
public class BroadcastFollowCamera : MonoBehaviour
{
    public Transform Ball;
    public Transform Batter;
    public BallPrototypeDirector Director;
    public Vector3 RestPosition = new Vector3(2.45f, 3.05f, 16.45f);
    public Vector3 LookPoint = new Vector3(-.18f, 1.05f, 1.6f);
    public float DeliveryFov = 44f;
    public float ShotFov = 55f;
    Camera lens;
    Vector3 positionVelocity, focusVelocity, smoothFocus;
    Vector3 shotSide;
    bool shot;
    float shotStart;

    void Awake()
    {
        lens = GetComponent<Camera>();
        smoothFocus = LookPoint;
    }

    void LateUpdate()
    {
        if (Director != null && Director.Replay != null && Director.Replay.Playing) return;
        if (Director != null && Director.BallInPlay && Ball != null)
        {
            if (!shot)
            {
                shot = true; shotStart = Time.time;
                Vector3 heading = Director.Ball.Body != null ? Vector3.ProjectOnPlane(Director.Ball.Body.linearVelocity,Vector3.up) : Vector3.back;
                if (heading.sqrMagnitude < .01f) heading = Vector3.back;
                // Fix the broadcast side at contact; a returning throw must
                // not swing the camera through 180 degrees.
                shotSide = (Vector3.Cross(Vector3.up,heading.normalized)*.65f - heading.normalized).normalized;
            }
            if (Time.time - shotStart < .13f) return;
            FollowShot(); return;
        }
        shot = false;
        FrameDelivery(Director != null && Director.DeliveryLive);
    }

    public void FrameDelivery(bool live, bool snap = false)
    {
        shot = false;
        Vector3 batter = Batter != null && Batter.gameObject.activeInHierarchy ? Batter.position : PitchDimensions.BatterCrease;
        Vector3 offset = new Vector3(Mathf.Clamp(batter.x,-1.4f,1.4f)*.45f,0,0);
        Vector3 desired = RestPosition + offset;
        // Maintain the same crease composition while the bowler approaches.
        Vector3 focus = LookPoint + offset;
        Blend(desired,focus,DeliveryFov,snap,.38f);
    }

    void FollowShot()
    {
        Vector3 ball = Ball.position;
        Vector3 v = Director.Ball.Body != null && !Director.Ball.Body.isKinematic ? Director.Ball.Body.linearVelocity : Vector3.zero;
        Vector3 ahead = ball + Vector3.ClampMagnitude(Vector3.ProjectOnPlane(v,Vector3.up)*.22f,7f);
        Fielder chaser = Director.Fielders != null ? Director.Fielders.ActiveChaser : null;
        Vector3 focus = chaser != null ? Vector3.Lerp(ahead,chaser.transform.position+Vector3.up*.75f,.43f) : ahead;
        float spread = chaser != null ? Vector3.Distance(ball,chaser.transform.position) : 6f;
        float distance = Mathf.Clamp(11f+spread*.56f,13f,40f);
        // Elevated sideline viewpoint, looking down enough to see turf,
        // the rolling ball and the intercept rather than a tiny ball alone.
        Vector3 desired = focus + shotSide*distance + Vector3.up*Mathf.Clamp(6f+distance*.25f,8f,16f);
        float ellipse = Mathf.Sqrt(desired.x*desired.x+desired.z*desired.z);
        if (ellipse > 63f) { desired.x *= 63f/ellipse; desired.z *= 63f/ellipse; }
        Blend(desired,focus,ShotFov,false,.32f);
    }

    void Blend(Vector3 position, Vector3 focus, float fov, bool snap, float damp)
    {
        if (snap)
        {
            transform.position = position; smoothFocus = focus;
            positionVelocity = focusVelocity = Vector3.zero;
        }
        else
        {
            transform.position = Vector3.SmoothDamp(transform.position,position,ref positionVelocity,damp,48f);
            smoothFocus = Vector3.SmoothDamp(smoothFocus,focus,ref focusVelocity,damp,70f);
        }
        Vector3 look = smoothFocus-transform.position;
        if (look.sqrMagnitude>.001f)
        {
            Quaternion rotation=Quaternion.LookRotation(look,Vector3.up);
            transform.rotation = snap ? rotation : Quaternion.Slerp(transform.rotation,rotation,1f-Mathf.Exp(-7f*Time.deltaTime));
        }
        if (lens != null) lens.fieldOfView = snap ? fov : Mathf.Lerp(lens.fieldOfView,fov,1f-Mathf.Exp(-4f*Time.deltaTime));
    }
}
