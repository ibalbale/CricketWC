using UnityEngine;

[DefaultExecutionOrder(200)]
public class CricketPlayerAnimationController : MonoBehaviour
{
    string legacyState = "stance";
    public string State { get => baked != null && baked.Ready ? baked.CurrentState : legacyState; private set => legacyState = value; }

    // The non-striker is an independent legacy role, not the approved V11
    // striker. Its own visual bat is non-colliding and follows the support hand.
    public bool NonStriker;
    public Transform SupportBat;

    public float GroundSpeed = 1.4f;
    AthleteMotion athlete;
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
    Vector3 restForward = Vector3.forward;
    Vector3 restOutRight = Vector3.right;
    HandPose rightPalm, leftPalm;
    float supportScale;
    float poseStarted;
    bool rolePoseReady;

    public bool HasRolePose => rolePoseReady;
    public Vector3 ModelForward => transform.TransformDirection(restForward).normalized;
    public Vector3 ModelRight => transform.TransformDirection(restOutRight).normalized;

    void Awake()
    {
        baked = GetComponent<V11BatterMotion>();
        athlete = GetComponent<AthleteMotion>();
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
        poseStarted = Time.time;
        actionUntil = Time.time + duration;
        if (baked != null && baked.Ready) baked.Play(state, duration);
        if (athlete != null && athlete.Ready)
        {
            string clip = state == "celebrate" || state == "wicket-pump" ?
                (player != null && player.Role == CricketRole.Bowler ? "Bowler_Wicket_Celebration" : "Fielder_Wicket_Celebration") :
                state == "throw" ? "Overarm_Throw" : state == "pickup" ? "Ground_Ball_Pickup" :
                state == "catch" ? "Catch_Chest_Height" : state == "run" ? "Fielder_Sprint" :
                state == "walk" ? "Fielder_Walk" :
                player != null && player.Role == CricketRole.Bowler ? "Bowler_Idle_Ball" : "Fielder_Ready_Idle";
            athlete.PlayClip(clip, state == "idle" || state == "stance" || state == "walk" || state == "run");
        }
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

    void LateUpdate() => EvaluatePose();

    internal void EvaluatePose()
    {
        if (baked != null && baked.Ready) return;
        if (athlete != null && athlete.Ready) { athlete.Tick(Time.deltaTime); return; }
        HoldBindPose();
        CacheBones();
        CacheRestPose();
        if (player == null) player = GetComponent<CricketPlayerController>();
        phase += Time.deltaTime * (State == "run" || State == "walk" ? Mathf.Clamp(GroundSpeed * 2.4f, 2f, 12f) : 2.2f);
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

        // Role-specific solver uses the actual directions between joint
        // centers, with a separate palm roll and finger curl. No Euler
        // assumptions about the FBX's mirrored arm axes.
        if (rolePoseReady && (NonStriker || (player != null && player.Role == CricketRole.Bowler)))
        {
            ApplyRolePose(moving, cycle, progress);
            return;
        }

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

    void ApplyRolePose(bool moving, float cycle, float progress)
    {
        Vector3 forward = ModelForward;
        Vector3 right = ModelRight;
        Vector3 down = Vector3.down;
        rightArm.localRotation = restRightArm;
        leftArm.localRotation = restLeftArm;
        rightForeArm.localRotation = restRightForeArm;
        leftForeArm.localRotation = restLeftForeArm;
        rightPalm.Reset();
        leftPalm.Reset();

        // Upper arms hang just outside the body. A visible bend in the
        // elbow places both wrists in front of, and clear of, the hips.
        Vector3 upperR = down + right * .23f + forward * (.12f + (moving ? cycle * .42f : 0f));
        Vector3 upperL = down - right * .23f + forward * (.12f - (moving ? cycle * .42f : 0f));
        Vector3 lowerR = down + right * .18f + forward * (.30f + (moving ? cycle * .55f : 0f));
        Vector3 lowerL = down - right * .18f + forward * (.30f - (moving ? cycle * .55f : 0f));
        float rightCurl = .13f, leftCurl = .13f;

        if (!NonStriker)
        {
            // A short one-arm fist pump on a wicket. The other elbow and
            // hand remain relaxed instead of the two static raised palms.
            if (State == "wicket-pump" || State == "celebrate")
            {
                float t = Mathf.Clamp01((Time.time - poseStarted) / 1.35f);
                float pump = Mathf.Sin(t * Mathf.PI);
                float raised = Mathf.SmoothStep(0f, 1f, pump);
                upperR = Vector3.Slerp(upperR.normalized,
                    (forward * .80f + right * .30f - Vector3.up * .25f).normalized, raised);
                lowerR = Vector3.Slerp(lowerR.normalized,
                    (Vector3.up - forward * .24f + right * .10f).normalized, raised);
                rightCurl = Mathf.Lerp(.13f, .95f, raised);
            }
            else if (State == "bowl-release")
            {
                float t = Mathf.SmoothStep(0f, 1f, progress);
                Vector3 ready = (down + forward * .5f + right * .22f).normalized;
                Vector3 raised = (Vector3.up + forward * .45f + right * .12f).normalized;
                upperR = Vector3.Slerp(ready, raised, t);
                lowerR = upperR;
                rightCurl = Mathf.Lerp(.9f, .08f, t);
                upperL = Vector3.Slerp((Vector3.up + forward).normalized, upperL.normalized, t);
            }
            else if (State == "bowl-follow-through")
            {
                // Ball physics already release on BowlNext: start the
                // visible arm just after release and follow it down.
                float t = Mathf.SmoothStep(0f, 1f, progress);
                Vector3 follow = (forward * .90f + Vector3.up * .65f + right * .13f).normalized;
                upperR = Vector3.Slerp(follow, upperR.normalized, t);
                lowerR = Vector3.Slerp(follow, lowerR.normalized, t);
                rightCurl = Mathf.Lerp(.05f, .13f, t);
            }
        }
        else
        {
            // The support arm is steadier than the free arm during a walk
            // or run, so the bat stays in that hand rather than swinging
            // through the player's legs.
            bool left = player != null && player.Attributes != null && player.Attributes.LeftHanded;
            if (left)
            {
                upperL = down - right * .28f + forward * .18f;
                lowerL = down - right * .14f + forward * .24f;
            }
            else
            {
                upperR = down + right * .28f + forward * .18f;
                lowerR = down + right * .14f + forward * .24f;
            }
        }

        AimBone(rightArm, rightForeArm, upperR);
        AimBone(leftArm, leftForeArm, upperL);
        AimBone(rightForeArm, rightHand, lowerR);
        AimBone(leftForeArm, leftHand, lowerL);

        rightPalm.Relax(rightHand.position - rightForeArm.position, right, rightCurl);
        leftPalm.Relax(leftHand.position - leftForeArm.position, -right, leftCurl);
        if (NonStriker && SupportBat != null)
        {
            bool left = player != null && player.Attributes != null && player.Attributes.LeftHanded;
            HandPose support = left ? leftPalm : rightPalm;
            Vector3 outward = left ? -right : right;
            Vector3 shaftUp = moving ? (Vector3.up * .76f + forward * .65f).normalized : Vector3.up;
            Vector3 grip = support.Grip(shaftUp, outward);
            // CreateBat uses a handle centered at local y=.28, cap at .44
            // and toe at -.53. Hold just below the cap. Match the single
            // visual prop to the hand once; it is never a physics bat.
            const float gripLocalY = .40f;
            if (supportScale <= 0f) supportScale = Mathf.Clamp((grip.y - transform.position.y) / .93f, .90f, 1.05f);
            Vector3 parentScale = SupportBat.parent != null ? SupportBat.parent.lossyScale : Vector3.one;
            SupportBat.localScale = new Vector3(supportScale / Mathf.Max(.0001f, Mathf.Abs(parentScale.x)),
                supportScale / Mathf.Max(.0001f, Mathf.Abs(parentScale.y)), supportScale / Mathf.Max(.0001f, Mathf.Abs(parentScale.z)));
            Vector3 face = Vector3.ProjectOnPlane(forward, shaftUp).normalized;
            SupportBat.SetPositionAndRotation(grip - shaftUp * (gripLocalY * supportScale), Quaternion.LookRotation(face, shaftUp));
            if (!SupportBat.gameObject.activeSelf) SupportBat.gameObject.SetActive(true);
        }
    }

    // Cache all bind rotations once. The FBX has separate skin and glove
    // meshes attached to these same finger joints, so curling the rig bends
    // the gloves too. Each finger bends about its true palm-side axis.
    sealed class HandPose
    {
        readonly Transform hand;
        readonly Transform[,] fingers = new Transform[5, 3];
        readonly Quaternion[,] rest = new Quaternion[5, 3];
        readonly Quaternion wristRest;
        readonly Quaternion localBasis;
        readonly float thumbSide;
        readonly float palmScale;
        readonly bool valid;
        Vector3 fingerForward;
        Vector3 palmInward;

        public HandPose(Transform hand, System.Func<string, Transform> find, string side)
        {
            this.hand = hand;
            if (hand == null) return;
            wristRest = hand.localRotation;
            string[] names = { "Index", "Middle", "Ring", "Little", "Thumb" };
            for (int i = 0; i < names.Length; i++)
                for (int j = 0; j < 3; j++)
                {
                    Transform bone = find(names[i] + (j + 1) + "." + side);
                    fingers[i, j] = bone;
                    if (bone != null) rest[i, j] = bone.localRotation;
                }
            if (fingers[0, 0] == null || fingers[1, 0] == null || fingers[3, 0] == null) return;
            Vector3 knuckle = (fingers[0, 0].position + fingers[3, 0].position) * .5f;
            Vector3 direction = knuckle - hand.position;
            if (direction.sqrMagnitude < .00001f) return;
            Quaternion basis = Quaternion.LookRotation(direction.normalized, Vector3.up);
            localBasis = Quaternion.Inverse(hand.rotation) * basis;
            thumbSide = Vector3.Dot(fingers[0, 0].position - fingers[3, 0].position, basis * Vector3.right) >= 0f ? 1f : -1f;
            palmScale = direction.magnitude / .08f;
            valid = true;
        }

        public bool Valid => valid;
        public void Reset()
        {
            if (hand == null) return;
            hand.localRotation = wristRest;
            for (int i = 0; i < 5; i++)
                for (int j = 0; j < 3; j++)
                    if (fingers[i, j] != null) fingers[i, j].localRotation = rest[i, j];
        }

        void Orient(Vector3 direction, Vector3 dorsum)
        {
            fingerForward = direction.normalized;
            Vector3 back = Vector3.ProjectOnPlane(dorsum, fingerForward).normalized;
            if (back.sqrMagnitude < .001f) back = Vector3.ProjectOnPlane(Vector3.up, fingerForward).normalized;
            if (back.sqrMagnitude < .001f) return;
            palmInward = -back;
            hand.rotation = Quaternion.LookRotation(fingerForward, back) * Quaternion.Inverse(localBasis);
        }

        public void Relax(Vector3 direction, Vector3 dorsum, float curl)
        {
            if (!valid) return;
            Orient(direction, dorsum);
            Bend(curl, true);
        }

        public Vector3 Grip(Vector3 shaftUp, Vector3 outward)
        {
            if (!valid) return hand.position;
            Reset();
            // Ensure the actual index/thumb side of either hand points to
            // the cap. This handles left/right without mirrored wrist rolls.
            Vector3 fingersDirection = Vector3.Cross(shaftUp * thumbSide, outward).normalized;
            Orient(fingersDirection, outward);
            Vector3 grip = Vector3.Lerp(hand.position, fingers[1, 0].position, .70f) + palmInward * (.050f * palmScale);
            Bend(.92f);
            // Thumb crosses the shaft toward the index finger; it never
            // points straight through the bat or away from the palm.
            if (fingers[4, 0] != null) AimBone(fingers[4, 0], fingers[4, 1], grip + shaftUp * (.035f * palmScale) - fingers[4, 0].position);
            if (fingers[4, 1] != null) AimBone(fingers[4, 1], fingers[4, 2], grip + shaftUp * (.015f * palmScale) - fingers[4, 1].position);
            return grip;
        }

        void Bend(float curl, bool closedFist = false)
        {
            Vector3 axis = Vector3.Cross(fingerForward, palmInward).normalized;
            if (axis.sqrMagnitude < .001f) return;
            for (int i = 0; i < 4; i++)
            {
                float variation = 1f + (i - 1.5f) * .045f;
                for (int j = 0; j < 3; j++)
                {
                    Transform bone = fingers[i, j];
                    if (bone == null) continue;
                    float angle = closedFist ? (j == 0 ? 70f : j == 1 ? 92f : 65f) :
                        (j == 0 ? 52f : j == 1 ? 64f : 43f);
                    bone.rotation = Quaternion.AngleAxis(angle * curl * variation, axis) * bone.rotation;
                }
            }
            for (int j = 0; j < 3; j++)
                if (fingers[4, j] != null)
                    fingers[4, j].rotation = Quaternion.AngleAxis((closedFist ? 30f : 15f) * curl, axis) * fingers[4, j].rotation;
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
        if (rightForeArm != null && leftForeArm != null && rightHand != null && leftHand != null)
        {
            Transform foot = FindBone("Foot.R");
            Transform toes = FindBone("Toes.R");
            if (foot != null && toes != null)
            {
                Vector3 forward = Vector3.ProjectOnPlane(toes.position - foot.position, Vector3.up);
                if (forward.sqrMagnitude > .00001f) restForward = transform.InverseTransformDirection(forward.normalized);
            }
            Vector3 right = Vector3.ProjectOnPlane(rightArm.position - leftArm.position, Vector3.up);
            if (right.sqrMagnitude > .00001f) restOutRight = transform.InverseTransformDirection(right.normalized);
            rightPalm = new HandPose(rightHand, FindBone, "R");
            leftPalm = new HandPose(leftHand, FindBone, "L");
            rolePoseReady = rightPalm.Valid && leftPalm.Valid;
        }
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
