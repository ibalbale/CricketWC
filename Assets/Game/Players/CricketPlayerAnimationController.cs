using UnityEngine;

[DefaultExecutionOrder(200)]
public class CricketPlayerAnimationController : MonoBehaviour
{
    string legacyState = "stance";
    public string State { get => baked != null && baked.Ready ? baked.CurrentState : legacyState; private set => legacyState = value; }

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
    float actionStarted;
    Transform rightThigh, leftThigh, rightShin, leftShin;
    Transform rightHand, leftHand;
    Quaternion restRightThigh, restLeftThigh, restRightShin, restLeftShin;
    CricketPlayerController player;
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
        player = GetComponent<CricketPlayerController>();
        animator = GetComponent<Animator>();
        HoldBindPose();
        CacheBones();
        CacheRestPose();
    }

    public void Play(string state, float duration = 0.4f)
    {
        State = state;
        actionStarted = Time.time;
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
        float cycle = Mathf.Sin(phase);
        float swing = moving ? cycle * 26f : 0f;
        float progress = Mathf.Clamp01((Time.time - actionStarted) / Mathf.Max(0.05f, actionUntil - actionStarted));
        float gesture = Mathf.Sin(progress * Mathf.PI);
        bool keeper = player != null && player.Role == CricketRole.Keeper;
        float crouch = keeper && !moving ? 0.5f : State == "pickup" ? gesture : 0f;

        // This is only the placeholder/legacy rig. The V11 batter returns
        // above, so its approved grip and wrist/elbow poses are never touched.
        if (hips != null) hips.localPosition = restHips + Vector3.down * (crouch * 0.15f) +
            Vector3.up * (moving ? 0.025f * Mathf.Abs(cycle) : 0f);
        if (spine != null) spine.localRotation = restSpine * Quaternion.Euler(crouch * 24f, 0f, 0f);
        SetLeg(rightThigh, restRightThigh, moving ? swing : -crouch * 28f);
        SetLeg(leftThigh, restLeftThigh, moving ? -swing : -crouch * 28f);
        SetLeg(rightShin, restRightShin, moving ? Mathf.Max(0f, -cycle) * 40f : crouch * 45f);
        SetLeg(leftShin, restLeftShin, moving ? Mathf.Max(0f, cycle) * 40f : crouch * 45f);

        if (rightArm != null) rightArm.localRotation = restRightArm * Quaternion.Euler(-102f + swing, 0f, 6f);
        if (leftArm != null) leftArm.localRotation = restLeftArm * Quaternion.Euler(-102f - swing, 0f, -6f);
        if (rightForeArm != null) rightForeArm.localRotation = restRightForeArm;
        if (leftForeArm != null) leftForeArm.localRotation = restLeftForeArm;

        Vector3 forward = transform.forward;
        if (keeper || State == "catch" || State == "pickup" || State == "celebrate" || State == "dive")
        {
            float lift = State == "celebrate" ? 1f : State == "catch" ? 0.35f :
                State == "pickup" ? -0.85f : State == "dive" ? -0.2f : -0.55f;
            Vector3 reach = forward + Vector3.up * lift;
            AimBone(rightArm, rightForeArm, reach - transform.right * 0.12f);
            AimBone(leftArm, leftForeArm, reach + transform.right * 0.12f);
            AimBone(rightForeArm, rightHand, reach + Vector3.up * 0.25f);
            AimBone(leftForeArm, leftHand, reach + Vector3.up * 0.25f);
        }
        else if (State == "throw")
        {
            Vector3 reach = Quaternion.AngleAxis(Mathf.Lerp(-120f, 25f, progress), transform.right) * forward;
            AimBone(rightArm, rightForeArm, reach);
            AimBone(rightForeArm, rightHand, reach);
        }
    }

    void SetLeg(Transform bone, Quaternion rest, float angle)
    {
        if (bone == null || bone.parent == null) return;
        Vector3 axis = bone.parent.InverseTransformDirection(transform.right);
        bone.localRotation = Quaternion.AngleAxis(angle, axis) * rest;
    }

    static void AimBone(Transform bone, Transform child, Vector3 direction)
    {
        if (bone == null || child == null || direction.sqrMagnitude < 0.001f) return;
        Vector3 current = child.position - bone.position;
        if (current.sqrMagnitude < 0.001f) return;
        bone.rotation = Quaternion.FromToRotation(current, direction) * bone.rotation;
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

        if (rightThigh != null) restRightThigh = rightThigh.localRotation;
        if (leftThigh != null) restLeftThigh = leftThigh.localRotation;
        if (rightShin != null) restRightShin = rightShin.localRotation;
        if (leftShin != null) restLeftShin = leftShin.localRotation;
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
            rightHand = FindBone("Hand.R");
            leftHand = FindBone("Hand.L");
            rightThigh = FindBone("UpperLeg.R");
            leftThigh = FindBone("UpperLeg.L");
            rightShin = FindBone("LowerLeg.R");
            leftShin = FindBone("LowerLeg.L");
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
