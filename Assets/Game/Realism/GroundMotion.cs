using UnityEngine;

// Single acceleration-limited translation per frame. The animation receives
// measured speed; it is not permitted to move the simulation actor itself.
public static class GroundMotion
{
    public static bool Step(Transform actor, Vector3 target, ref float speed,
        float maximum, float acceleration = 5f, float braking = 7f, bool reversed = false)
    {
        float dt = Time.deltaTime;
        Vector3 delta = target - actor.position;
        delta.y = 0;
        float gap = delta.magnitude;
        if (gap < .035f)
        {
            actor.position = new Vector3(target.x, actor.position.y, target.z);
            speed = 0;
            return true;
        }
        Vector3 heading = delta / gap;
        var animation = actor.GetComponentInChildren<CricketPlayerAnimationController>();
        Vector3 facing = animation != null && animation.HasRolePose ? animation.ModelForward :
            (reversed ? -actor.forward : actor.forward);
        facing = Vector3.ProjectOnPlane(facing, Vector3.up).normalized;
        if (facing.sqrMagnitude < .01f) facing = actor.forward;
        Quaternion goal = Quaternion.FromToRotation(facing, heading) * actor.rotation;
        actor.rotation = Quaternion.RotateTowards(actor.rotation, goal, 540f * dt);
        float alignment = Mathf.Clamp01(Vector3.Dot(facing, heading) * .65f + .35f);
        float wanted = Mathf.Min(maximum, Mathf.Sqrt(2f * braking * gap)) * Mathf.Max(.18f, alignment);
        speed = Mathf.MoveTowards(speed, wanted, (speed < wanted ? acceleration : braking) * dt);
        actor.position += heading * Mathf.Min(gap, speed * dt);
        return false;
    }

    public static void Animate(Transform actor, float speed, bool approach = false)
    {
        var role = actor.GetComponentInChildren<AthleteMotion>();
        if (role != null && role.Ready) { role.Locomote(speed, approach); return; }
        var animation = actor.GetComponentInChildren<CricketPlayerAnimationController>();
        if (animation == null) return;
        string state = speed < .12f ? "stance" : speed < 2.0f ? "walk" : "run";
        if (animation.State != state) animation.Play(state, 1f);
        animation.GroundSpeed = speed;
        var v11 = actor.GetComponentInChildren<V11BatterMotion>();
        if (v11 != null) v11.SetTravelSpeed(speed);
    }
}
