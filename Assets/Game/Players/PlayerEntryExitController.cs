using UnityEngine;

public class PlayerEntryExitController : MonoBehaviour
{
    public Transform Actor;
    public CricketPlayerAnimationController Animation;
    public Vector3 Pavilion = new Vector3(-8f, 0f, 16.5f);
    public float Speed = 3.1f;

    Vector3 goal;
    bool moving;
    bool leaving;
    float reactionUntil;

    public bool Busy => moving;
    public bool Arrived => !moving;

    public void WalkIn(Transform actor, Vector3 crease)
    {
        Actor = actor;
        if (Actor == null)
        {
            return;
        }

        Actor.gameObject.SetActive(true);
        Actor.position = new Vector3(Pavilion.x, 0f, Pavilion.z);
        goal = new Vector3(crease.x, 0f, crease.z);
        moving = true;
        leaving = false;
        Face(goal);
        if (Animation != null)
        {
            Animation.Play("walk", 8f);
        }
    }

    public void WalkOff(Transform actor)
    {
        Actor = actor;
        if (Actor == null)
        {
            return;
        }

        goal = new Vector3(Pavilion.x, 0f, Pavilion.z);
        moving = true;
        leaving = true;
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
        if (Actor == null)
        {
            return;
        }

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
        Vector3 next = Vector3.MoveTowards(Actor.position, goal, Speed * Time.deltaTime);
        next.y = 0f;
        Actor.position = next;
        Face(goal);
        if (Animation != null)
        {
            Animation.Play("walk", 0.3f);
        }

        if (Vector3.Distance(Actor.position, goal) < 0.2f)
        {
            moving = false;
            if (leaving)
            {
                Actor.gameObject.SetActive(false);
            }
            else
            {
                Actor.rotation = Quaternion.identity;
                if (Animation != null)
                {
                    Animation.Play("stance", 0.2f);
                }
            }
        }
    }

    void Face(Vector3 target)
    {
        Vector3 look = target - Actor.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
        {
            Actor.rotation = Quaternion.Slerp(Actor.rotation, Quaternion.LookRotation(-look), 8f * Time.deltaTime);
        }
    }
}
