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
    bool loop, shot;
    string state = "";
    string pending;
    float pendingDuration;
    public bool Ready { get; private set; }
    public float NormalizedTime { get; private set; }
    public float ActiveLength { get; private set; }
    public bool ShotPlaying => shot;
    public const float ContactPhase = 0.53f;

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
        {
            return Mathf.Max(0.2f, clip.length);
        }

        return 1.8f;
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
        ActiveLength = Mathf.Max(0.1f, active.length);
        seconds = shot ? ActiveLength : (duration > 0f ? duration : ActiveLength);
        NormalizedTime = 0f;
        Sample(0f);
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
            NormalizedTime = Mathf.Repeat(elapsed / seconds, 1f);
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
        // The match owns position, facing and scale. FBX keys only pose the model.
        Vector3 p = transform.localPosition;
        Quaternion r = transform.localRotation;
        Vector3 s = transform.localScale;
        active.SampleAnimation(gameObject, normalized * active.length);
        transform.localPosition = p;
        transform.localRotation = r;
        transform.localScale = s;
    }
}
