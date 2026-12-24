using UnityEngine;

public class CricketPlayerAnimationController : MonoBehaviour
{
    public string State { get; private set; } = "stance";

    Animator animator;
    Transform hips;
    Transform spine;
    Transform rightArm;
    Transform leftArm;
    float phase;
    float actionUntil;
    Vector3 restHips;

    void Awake()
    {
        animator = GetComponent<Animator>();
        CacheBones();
    }

    public void Play(string state, float duration = 0.4f)
    {
        State = state;
        actionUntil = Time.time + duration;
        if (animator != null && animator.runtimeAnimatorController != null)
        {
            animator.SetFloat("Move", state == "walk" || state == "run" ? 1f : 0f);
            if (state == "shot")
            {
                animator.SetTrigger("Shot");
            }

            if (state == "celebrate")
            {
                animator.SetTrigger("Celebrate");
            }
        }
    }

    void LateUpdate()
    {
        CacheBones();
        phase += Time.deltaTime * (State == "run" || State == "walk" ? 8f : 2.2f);
        if (Time.time > actionUntil && State != "stance" && State != "walk" && State != "run")
        {
            State = "stance";
        }

        float bob = Mathf.Sin(phase) * (State == "run" ? 0.04f : 0.015f);
        if (hips != null)
        {
            hips.localPosition = restHips + Vector3.up * bob;
        }

        if (spine != null)
        {
            float lean = State == "shot" ? 12f : State == "disappointed" ? 18f : State == "celebrate" ? -8f : 4f;
            spine.localRotation = Quaternion.Euler(lean, State == "shot" ? 16f : 0f, 0f);
        }

        if (rightArm != null)
        {
            float swing = State == "shot" ? Mathf.Sin(Mathf.Clamp01(1f - (actionUntil - Time.time) / 0.38f) * Mathf.PI) * 55f : 12f;
            rightArm.localRotation = Quaternion.Euler(swing, 8f, -18f);
        }

        if (leftArm != null)
        {
            leftArm.localRotation = Quaternion.Euler(State == "celebrate" ? -70f : 16f, -6f, 16f);
        }
    }

    void CacheBones()
    {
        if (animator != null && animator.isHuman)
        {
            hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            spine = animator.GetBoneTransform(HumanBodyBones.Spine);
            rightArm = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
            leftArm = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
        }

        if (hips == null)
        {
            hips = FindBone("Hips");
            spine = FindBone("Spine");
            rightArm = FindBone("UpperArm.R");
            leftArm = FindBone("UpperArm.L");
        }

        if (hips != null && restHips == Vector3.zero)
        {
            restHips = hips.localPosition;
        }
    }

    Transform FindBone(string name)
    {
        Transform[] children = GetComponentsInChildren<Transform>(true);
        for (int i = 0; i < children.Length; i++)
        {
            if (children[i].name == name)
            {
                return children[i];
            }
        }

        return null;
    }
}
