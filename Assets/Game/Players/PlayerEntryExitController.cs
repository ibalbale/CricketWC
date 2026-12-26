using UnityEngine;

public class PlayerEntryExitController : MonoBehaviour
{
    public Transform Actor;
    public CricketPlayerAnimationController Animation;
    public Vector3 Pavilion = new Vector3(-8f, 0f, 16.5f);
    public float Speed = 1.75f;
    float groundSpeed;

    Vector3 goal;
    bool moving;
    Quaternion arrivalFacing;
    bool leaving;
    float reactionUntil;
    bool walkPlaying;
    public bool Leaving => moving && leaving;
    public bool Reacting => Leaving && Time.time < reactionUntil;

    public bool Busy => moving;
    public bool Arrived => !moving;

    public void WalkIn(Transform actor, Vector3 crease, Quaternion? facing = null)
    {
        Actor = actor;
        if (Actor == null)
        {
            return;
        }

        Animation = Actor.GetComponentInChildren<CricketPlayerAnimationController>(true);
        arrivalFacing = facing ?? Quaternion.identity;
        Actor.gameObject.SetActive(true);
        Actor.position = new Vector3(Pavilion.x, 0f, Pavilion.z);
        goal = new Vector3(crease.x, 0f, crease.z);
        groundSpeed = 0;
        moving = true;
        leaving = false;
        Face(goal, true);
        // The actor is recycled after reaching the pavilion; a fresh entry
        // must not resume the previous walk cycle or inherit its pose.
        if (Animation != null) Animation.Play("stance", 0.1f);
        BeginWalk();
    }

    public void WalkOff(Transform actor)
    {
        Actor = actor;
        if (Actor == null)
        {
            return;
        }

        Animation = Actor.GetComponentInChildren<CricketPlayerAnimationController>(true);
        goal = new Vector3(Pavilion.x, 0f, Pavilion.z);
        groundSpeed = 0;
        moving = true;
        leaving = true;
        walkPlaying = false;
        reactionUntil = Time.time + 1.2f;
        if (Animation != null)
        {
            Animation.Play("disappointed", 1.2f);
        }
    }

    public void SnapToCrease(Transform actor, Vector3 crease)
    {
        Actor = actor;
        moving = false;
        leaving = false;
        walkPlaying = false;
        if (Actor == null)
        {
            return;
        }

        Animation = Actor.GetComponentInChildren<CricketPlayerAnimationController>(true);
        Actor.gameObject.SetActive(true);
        Actor.position = new Vector3(crease.x, 0f, crease.z);
        Actor.rotation = Quaternion.identity;
        if (Animation != null)
        {
            Animation.Play("stance", 0.2f);
        }
    }

    void Update()
    {
        if (!moving || Actor == null)
        {
            return;
        }

        if (leaving && Time.time < reactionUntil) return;
        if (!walkPlaying) BeginWalk();
        bool arrived = GroundMotion.Step(Actor, goal, ref groundSpeed, Speed,
            reversed: Actor.GetComponent<CricketPlayerController>() == null);
        GroundMotion.Animate(Actor, groundSpeed);
        if (arrived)
        {
            moving = false;
            walkPlaying = false;
            if (leaving)
            {
                Actor.gameObject.SetActive(false);
            }
            else
            {
                Actor.position = goal;
                Actor.rotation = arrivalFacing;
                if (Animation != null)
                {
                    Animation.Play("stance", 0.2f);
                }
            }
        }
    }

    void BeginWalk()
    {
        walkPlaying = true;
        if (Animation != null) Animation.Play("walk", 1.3f);
    }

    void Face(Vector3 target, bool snap = false)
    {
        Vector3 look = target - Actor.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
        {
            // The striker is a wrapper whose child model is reversed,
            // while the directly spawned non-striker has its own orientation.
            Vector3 forward = Actor.GetComponent<CricketPlayerController>() != null ? look : -look;
            Quaternion rotation = Quaternion.LookRotation(forward);
            if (Animation != null && Animation.NonStriker && Animation.HasRolePose)
                rotation = Quaternion.FromToRotation(Animation.ModelForward, look.normalized) * Actor.rotation;
            Actor.rotation = snap ? rotation : Quaternion.Slerp(Actor.rotation, rotation, 1f - Mathf.Exp(-8f * Time.deltaTime));
        }
    }
}
