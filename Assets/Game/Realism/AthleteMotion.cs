using System;
using System.Collections.Generic;
using UnityEngine;

// The role rig is independently replaceable: the same Generic bone paths
// and named actions are its contract. Never sample this on the V11 striker.
public sealed class AthleteMotion : MonoBehaviour
{
    public const string ResourcePath = "Athletes/CricketBowlerFielder_Animated";
    readonly Dictionary<string, AnimationClip> clips = new Dictionary<string, AnimationClip>();
    AnimationClip clip;
    float time, rate = 1;
    bool loop;
    public bool Ready { get; private set; }
    public string Current { get; private set; }
    public float TimeInClip => time;
    public float Length => clip != null ? clip.length : 0;
    public bool Finished => clip != null && !loop && time >= clip.length;
    public Transform RightPalm { get; private set; }

    public bool Initialize()
    {
        foreach (AnimationClip c in Resources.LoadAll<AnimationClip>(ResourcePath))
        {
            string n = c.name;
            int i = n.LastIndexOf('|');
            clips[i >= 0 ? n.Substring(i + 1) : n] = c;
        }
        RightPalm = BallGrip.FindOrCreate(transform);
        Ready = RightPalm != null && clips.ContainsKey("Right_Arm_Medium_Pace") &&
            clips.ContainsKey("Fielder_Walk") && clips.ContainsKey("Overarm_Throw");
        if (Ready)
        {
            var animator = GetComponent<Animator>();
            if (animator != null) animator.enabled = false;
        }
        return Ready;
    }

    public bool PlayClip(string name, bool repeat = false, float speed = 1f)
    {
        if (!Ready || !clips.TryGetValue(name, out AnimationClip next)) return false;
        if (Current == name && repeat && loop) { rate = Mathf.Max(.1f, speed); return true; }
        Current = name; clip = next; time = 0; loop = repeat; rate = Mathf.Max(.1f, speed);
        Sample(0); return true;
    }

    public void Sample(float seconds)
    {
        if (clip == null) return;
        time = Mathf.Clamp(seconds, 0, clip.length);
        // Do not let imported root transforms alter the simulation actor.
        Vector3 pos = transform.position;
        Quaternion rot = transform.rotation;
        Vector3 scale = transform.localScale;
        clip.SampleAnimation(gameObject, time);
        transform.SetPositionAndRotation(pos, rot);
        transform.localScale = scale;
    }

    public void Tick(float delta)
    {
        if (clip == null) return;
        float t = time + delta * rate;
        Sample(loop ? Mathf.Repeat(t, Mathf.Max(.001f, clip.length)) : Mathf.Min(t, clip.length));
    }

    public void Locomote(float speed, bool approach = false)
    {
        // Source pack gait speeds are intentionally modest; match gait
        // frequency to travel speed rather than running a fixed loop.
        if (speed < .12f) { PlayClip("Fielder_Ready_Idle", true); return; }
        if (approach) { PlayClip("Fast_Bowling_Run_Up", true, speed / 2.35f); return; }
        if (speed < 2.1f) PlayClip("Fielder_Walk", true, speed / .96f);
        else if (speed < 3.8f) PlayClip("Fielder_Jog", true, speed / 1.46f);
        else PlayClip("Fielder_Sprint", true, speed / 2.62f);
    }

    public static string DeliveryClip(DeliveryKind kind)
    {
        switch (kind)
        {
            case DeliveryKind.OffSpin: return "Right_Arm_Off_Spin";
            case DeliveryKind.LegSpin: return "Right_Arm_Leg_Spin";
            case DeliveryKind.Medium: return "Right_Arm_Medium_Pace";
            default: return "Right_Arm_Fast_Delivery";
        }
    }

    // Exact sample times from the authored Blender animation manifest.
    public static float ReleaseTime(DeliveryKind kind)
    {
        switch (kind)
        {
            case DeliveryKind.OffSpin: return 39f / 30f;
            case DeliveryKind.LegSpin: return 40f / 30f;
            case DeliveryKind.Medium: return 29f / 30f;
            default: return 27f / 30f;
        }
    }
}

public static class BallGrip
{
    public static Transform FindOrCreate(Transform actor)
    {
        if (actor == null) return null;
        Transform hand = null, middle = null, index = null;
        foreach (Transform t in actor.GetComponentsInChildren<Transform>(true))
        {
            if (t.name == "BallGrip.R") return t;
            if (t.name == "Hand.R") hand = t;
            if (t.name == "Middle1.R") middle = t;
            if (t.name == "Index1.R") index = t;
        }
        if (hand == null) return null;
        GameObject socket = new GameObject("BallGrip.R");
        socket.transform.SetParent(hand, false);
        // The middle knuckle direction gives the palm's length, avoiding
        // assumptions about imported mirrored local axes.
        Vector3 center = middle != null ? Vector3.Lerp(hand.position, middle.position, .72f) : hand.position;
        if (index != null) center = Vector3.Lerp(center, index.position, .18f);
        Vector3 palmNormal = hand.forward;
        if (middle != null && index != null)
        {
            Vector3 n = Vector3.Cross(middle.position - hand.position, index.position - hand.position);
            if (n.sqrMagnitude > .000001f) palmNormal = n.normalized;
        }
        // Calibrated socket may be supplied on a replacement rig instead.
        socket.transform.position = center + palmNormal * .025f;
        return socket.transform;
    }
}
