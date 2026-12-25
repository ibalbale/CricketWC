using UnityEngine;

[DefaultExecutionOrder(200)]
public class CricketPlayerAnimationController : MonoBehaviour
{
    public string State { get; private set; } = "stance";

    Animator animator;
    V11BatterMotion baked;
    Transform hips;
    Transform spine;
    Transform rightArm;
    Transform leftArm;
    Transform rightForeArm;
    Transform leftForeArm;
    float phase;
    float actionUntil;
    Vector3 restHips;
    bool restHipsCached;
    bool restCached;
    Quaternion restSpine;
    Quaternion restRightArm;
    Quaternion restLeftArm;
    Quaternion restRightForeArm;
    Quaternion restLeftForeArm;

    void Awake()
    {
        baked = GetComponent<V11BatterMotion>();
        if (baked != null && baked.Ready) return;
        animator = GetComponent<Animator>();
        HoldBindPose();
        CacheBones();
        CacheRestPose();
    }

    public void Play(string state, float duration = 0.4f)
    {
        State = state;
        actionUntil = Time.time + duration;
        if (baked != null && baked.Ready) baked.Play(state, duration);
    }

    public void PlayShot(ShotDirection direction, ShotIntent intent, float duration = 0.45f)
    {
        if (baked != null && baked.Ready)
        {
            State = "shot";
            baked.PlayShot(direction, intent, duration);
        }
        else Play("shot", duration);
    }

    void LateUpdate()
    {
        if (baked != null && baked.Ready) return;
        HoldBindPose();
        CacheBones();
        CacheRestPose();
        phase += Time.deltaTime * (State == "run" || State == "walk" ? 8f : 2.2f);
        if (Time.time > actionUntil && State != "stance" && State != "walk" && State != "run")
        {
            State = "stance";
        }

        if (hips != null)
        {
            hips.localPosition = restHips;
        }

        if (spine != null)
        {
            spine.localRotation = restSpine;
        }

        bool moving = State == "run" || State == "walk";
        float swing = moving ? Mathf.Sin(phase) * 14f : 0f;

        if (rightArm != null)
        {
            rightArm.localRotation = restRightArm * Quaternion.Euler(-102f + swing, 0f, 6f);
        }

        if (leftArm != null)
        {
            leftArm.localRotation = restLeftArm * Quaternion.Euler(-102f - swing, 0f, -6f);
        }

        if (rightForeArm != null)
        {
            rightForeArm.localRotation = restRightForeArm;
        }

        if (leftForeArm != null)
        {
            leftForeArm.localRotation = restLeftForeArm;
        }
    }

    void HoldBindPose()
    {
        if (animator == null)
        {
            return;
        }

        animator.applyRootMotion = false;
        animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
        if (animator.avatar != null && animator.avatar.isHuman)
        {
            animator.avatar = null;
        }

        animator.enabled = false;
    }

    void CacheRestPose()
    {
        if (restCached || rightArm == null || leftArm == null)
        {
            return;
        }

        if (spine != null)
        {
            restSpine = spine.localRotation;
        }

        restRightArm = rightArm.localRotation;
        restLeftArm = leftArm.localRotation;
        if (rightForeArm != null)
        {
            restRightForeArm = rightForeArm.localRotation;
        }

        if (leftForeArm != null)
        {
            restLeftForeArm = leftForeArm.localRotation;
        }

        restCached = true;
    }

    void CacheBones()
    {
        if (hips == null)
        {
            hips = FindBone("Hips");
            spine = FindBone("Spine");
            rightArm = FindBone("UpperArm.R");
            leftArm = FindBone("UpperArm.L");
            rightForeArm = FindBone("LowerArm.R");
            leftForeArm = FindBone("LowerArm.L");
        }

        if (hips != null && !restHipsCached)
        {
            restHips = hips.localPosition;
            restHipsCached = true;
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
