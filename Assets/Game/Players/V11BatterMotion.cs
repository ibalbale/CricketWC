using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Samples the authored Generic FBX clips. The bat is part of this rig;
/// never add the legacy grip attachment or procedural arm override.</summary>
[DefaultExecutionOrder(210)]
public sealed class V11BatterMotion : MonoBehaviour
{
    public const string ResourcePath = "GripV11/CricketBatsman_V11_Gameplay";
    readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
    AnimationClip active;
    float started, seconds;
    float gaitPhase, gaitSpeed = 1.4f;
    public void SetTravelSpeed(float speed) => gaitSpeed = Mathf.Max(0, speed);
    bool loop, shot;
    string state = "";
    string pending;
    float pendingDuration;
    public bool Ready { get; private set; }
    public float NormalizedTime { get; private set; }
    public float ActiveLength { get; private set; }
    public bool ShotPlaying => shot;
    public const float ContactPhase = 0.46f;
    public string CurrentState => state;
    public float ShotPlaybackScale = 0.43f;
    readonly Dictionary<string, Vector3> contactCenters = new Dictionary<string, Vector3>();
    Transform bottomGrip, topGrip, freeUpper, freeLower, freeHand;
    Quaternion freeUpperRest, freeLowerRest, freeHandRest;
    bool stabilizeFreeArm;
    const float AuthoredGripSpacing = 0.115f;

    public bool Initialize(AnimationClip[] imported)
    {
        foreach (AnimationClip clip in imported)
        {
            string name = clip.name;
            int separator = name.LastIndexOf('|');
            if (separator >= 0) name = name.Substring(separator + 1);
            clips[name] = clip;
        }
        Ready = clips.ContainsKey("Batting_Ready_V11") && clips.ContainsKey("V11_Straight_Drive")
            && Array.Exists(GetComponentsInChildren<Transform>(true), t => t.name == "BatController");
        if (Ready && clips.Count < 18) Debug.LogWarning("V11: fewer than 18 animation clips were imported.");
        if (!Ready) return false;
        Animator animator = GetComponent<Animator>();
        // SampleAnimation evaluates the Generic transform curves directly, without
        // an Animator Controller or root motion competing with the match actor.
        if (animator != null) animator.enabled = false;
        Transform[] bones = GetComponentsInChildren<Transform>(true);
        bottomGrip = Array.Find(bones, t => t.name == "BottomHandGrip");
        topGrip = Array.Find(bones, t => t.name == "TopHandGrip");
        freeUpper = Array.Find(bones, t => t.name == "UpperArm.L");
        freeLower = Array.Find(bones, t => t.name == "LowerArm.L");
        freeHand = Array.Find(bones, t => t.name == "Hand.L");
        // Sample the actual imported contact pose once per authored shot.
        // The world target follows the player's current crease position.
        foreach (var pair in clips)
        {
            if (!IsShotClip(pair.Key)) continue;
            SampleRaw(pair.Value, ContactPhaseFor(pair.Key));
            if (TryGetBladeSegment(out Vector3 a, out Vector3 b))
                contactCenters[pair.Key] = transform.InverseTransformPoint(Vector3.Lerp(a, b, 0.52f));
        }
        Play("stance", 0.2f);
        return true;
    }

    public void Play(string next, float duration)
    {
        if (!Ready) return;
        if (shot && (next == "run" || next == "walk"))
        {
            pending = next;
            pendingDuration = duration;
            return;
        }
        // Entry/exit calls walk each frame; do not restart the gait cycle.
        if (state == next && (loop || next == "stance" || next == "idle")) return;
        shot = false;
        pending = null;
        string name = next == "walk" ? "V11_Walk_With_Bat" :
            next == "run" ? "V11_Run_Between_Wickets" :
            next == "disappointed" ? "V11_Wicket_Disappointed" :
            next == "celebrate" ? "V11_Boundary_Celebration" :
            "Batting_Ready_V11";
        bool moving = next == "walk" || next == "run";
        StartClip(name, next, moving, moving ? 0f : duration);
    }

    public void PlayShot(ShotDirection direction, ShotIntent intent, float duration)
    {
        if (!Ready) return;
        shot = true;
        pending = null;
        StartClip(ClipFor(direction, intent), "shot", false, duration);
    }

    public float LengthFor(ShotDirection direction, ShotIntent intent)
    {
        AnimationClip clip;
        if (clips.TryGetValue(ClipFor(direction, intent), out clip) && clip != null)
            return Mathf.Clamp(clip.length * ShotPlaybackScale, 0.58f, 0.85f);
        return 0.72f;
    }

    public static float ContactPhaseFor(string clip)
    {
        // Source animation contact frames from the V11 bake manifest.
        switch (clip)
        {
            case "V11_Forward_Defensive": return 24f / 49f;
            case "V11_Straight_Drive":
            case "V11_Cover_Drive":
            case "V11_On_Drive": return 25f / 54f;
            case "V11_Square_Cut": return 23f / 50f;
            case "V11_Late_Cut": return 23f / 46f;
            case "V11_Pull_Shot": return 24f / 52f;
            case "V11_Hook_Shot": return 25f / 53f;
            case "V11_Sweep_Shot": return 28f / 60f;
            case "V11_Lofted_Straight_Drive":
            case "V11_Lofted_Cover_Drive": return 26f / 57f;
            case "V11_Leg_Glance": return 24f / 48f;
            default: return ContactPhase;
        }
    }

    static bool IsShotClip(string name) => name.StartsWith("V11_") &&
        !name.Contains("Walk") && !name.Contains("Run_") &&
        !name.Contains("Disappointed") && !name.Contains("Celebration");

    public bool TryGetContactCenter(ShotDirection direction, ShotIntent intent, out Vector3 center)
    {
        if (contactCenters.TryGetValue(ClipFor(direction, intent), out Vector3 local))
        {
            center = transform.TransformPoint(local);
            return true;
        }
        center = transform.position;
        return false;
    }

    // The two grip markers provide the bat shaft axis independently of
    // Blender/FBX bone-axis conventions. The blade extends away from the cap.
    public bool TryGetBladeSegment(out Vector3 basis, out Vector3 tip)
    {
        basis = tip = transform.position;
        if (bottomGrip == null || topGrip == null) return false;
        Vector3 delta = bottomGrip.position - topGrip.position;
        float separation = delta.magnitude;
        if (separation < 0.02f || separation > 0.5f) return false;
        Vector3 axis = delta / separation;
        float scale = separation / AuthoredGripSpacing;
        basis = bottomGrip.position + axis * (0.18f * scale);
        tip = bottomGrip.position + axis * (0.78f * scale);
        return true;
    }

    public static string ClipFor(ShotDirection direction, ShotIntent intent)
    {
        if (intent == ShotIntent.Defensive) return "V11_Forward_Defensive";
        if (intent == ShotIntent.Lofted)
        {
            if (direction == ShotDirection.PullShot) return "V11_Hook_Shot";
            if (direction == ShotDirection.LegGlance) return "V11_Sweep_Shot";
            if (direction == ShotDirection.CoverDrive || direction == ShotDirection.ExtraCoverDrive) return "V11_Lofted_Cover_Drive";
            if (direction == ShotDirection.OnDrive) return "V11_On_Drive";
            if (direction == ShotDirection.SquareCut || direction == ShotDirection.LateCut) return "V11_Square_Cut";
            return "V11_Lofted_Straight_Drive";
        }
        switch (direction)
        {
            case ShotDirection.CoverDrive:
            case ShotDirection.ExtraCoverDrive: return "V11_Cover_Drive";
            case ShotDirection.OnDrive: return "V11_On_Drive";
            case ShotDirection.SquareCut: return "V11_Square_Cut";
            case ShotDirection.LateCut: return "V11_Late_Cut";
            case ShotDirection.LegGlance: return "V11_Leg_Glance";
            case ShotDirection.PullShot: return "V11_Pull_Shot";
            default: return "V11_Straight_Drive";
        }
    }

    void StartClip(string name, string next, bool repeat, float duration)
    {
        if (!clips.TryGetValue(name, out active)) active = clips["Batting_Ready_V11"];
        state = next;
        loop = repeat;
        started = Time.time;
        gaitPhase = 0;
        float sourceLength = Mathf.Max(0.1f, active.length);
        seconds = duration > 0f ? duration : sourceLength;
        ActiveLength = seconds;
        NormalizedTime = 0f;
        stabilizeFreeArm = repeat && (next == "walk" || next == "run") &&
            freeUpper != null && freeLower != null && freeHand != null;
        SampleRaw(active, 0f);
        if (stabilizeFreeArm)
        {
            // The FBX walk/run has abrupt 109–165 degree free-arm roll flips.
            // Retain the stable first pose and add one smooth gait swing.
            // The right arm, hand, fingers and BatController stay authored.
            freeUpperRest = freeUpper.localRotation;
            freeLowerRest = freeLower.localRotation;
            freeHandRest = freeHand.localRotation;
            StabilizeFreeArm(0f);
        }
    }

    void LateUpdate()
    {
        if (!Ready || active == null) return;
        float elapsed = Mathf.Max(0f, Time.time - started);
        if (state == "stance" || state == "idle")
        {
            NormalizedTime = 0f;
            return;
        }
        if (loop)
        {
            // Match playback to travel distance. No wrist, grip or shot
            // transforms are modified by locomotion speed.
            float authoredStride = state == "run" ? 1.84f : 1.28f;
            gaitPhase += Time.deltaTime * gaitSpeed / authoredStride;
            NormalizedTime = Mathf.Repeat(gaitPhase, 1f);
            Sample(NormalizedTime);
            return;
        }
        NormalizedTime = Mathf.Clamp01(elapsed / seconds);
        Sample(NormalizedTime);
        if (elapsed < seconds) return;
        string next = pending ?? "stance";
        float duration = pendingDuration;
        shot = false;
        pending = null;
        Play(next, duration);
    }

    void Sample(float normalized)
    {
        SampleRaw(active, normalized);
        if (stabilizeFreeArm) StabilizeFreeArm(normalized);
    }

    void StabilizeFreeArm(float normalized)
    {
        float phase = Mathf.Sin(normalized * Mathf.PI * 2f);
        float amplitude = state == "run" ? 22f : 12f;
        Vector3 upperAxis = freeUpper.parent.InverseTransformDirection(transform.right);
        freeUpper.localRotation = Quaternion.AngleAxis(phase * amplitude, upperAxis) * freeUpperRest;
        freeLower.localRotation = freeLowerRest;
        freeHand.localRotation = freeHandRest;
    }

    void SampleRaw(AnimationClip clip, float normalized)
    {
        // The match owns position, facing and scale. FBX keys only pose the model.
        Vector3 p = transform.localPosition;
        Quaternion r = transform.localRotation;
        Vector3 s = transform.localScale;
        clip.SampleAnimation(gameObject, normalized * clip.length);
        transform.localPosition = p;
        transform.localRotation = r;
        transform.localScale = s;
    }
}
