using UnityEngine;

public class PlayerEntryExitController : MonoBehaviour
{
    public Transform Actor;
    public CricketPlayerAnimationController Animation;
    public Vector3 Pavilion = new Vector3(0f, 0f, -78f);
    public float Speed = 2.4f;

    Vector3 goal;
    bool moving;
    bool leaving;

    public bool Busy => moving;
    public bool Arrived => !moving;

    public void WalkIn(Transform actor, Vector3 crease)
    {
        Actor = actor;
        if (Actor == null)
        {
            return;
        }

        Actor.position = Pavilion;
        goal = crease;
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

        goal = Pavilion;
        moving = true;
        leaving = true;
        Face(goal);
        if (Animation != null)
        {
            Animation.Play("disappointed", 1.2f);
        }
    }

    void Update()
    {
        if (!moving || Actor == null)
        {
            return;
        }

        Actor.position = Vector3.MoveTowards(Actor.position, goal, Speed * Time.deltaTime);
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
            else if (Animation != null)
            {
                Animation.Play("stance", 0.2f);
            }
        }
    }

    void Face(Vector3 target)
    {
        Vector3 look = target - Actor.position;
        look.y = 0f;
        if (look.sqrMagnitude > 0.01f)
        {
            Actor.rotation = Quaternion.Slerp(Actor.rotation, Quaternion.LookRotation(look), 8f * Time.deltaTime);
        }
    }
}
