using UnityEngine;

public class BatGripController : MonoBehaviour
{
    public Transform Bat;
    public Transform RightHand;
    public Transform LeftHand;
    public Transform RightGrip;
    public Transform LeftGrip;
    public bool LeftHanded;

    public void Bind(Transform bat, Animator animator, bool leftHanded)
    {
        Bat = bat;
        LeftHanded = leftHanded;
        if (animator != null && animator.isHuman)
        {
            RightHand = animator.GetBoneTransform(leftHanded ? HumanBodyBones.LeftHand : HumanBodyBones.RightHand);
            LeftHand = animator.GetBoneTransform(leftHanded ? HumanBodyBones.RightHand : HumanBodyBones.LeftHand);
        }

        if (RightHand == null)
        {
            RightHand = FindBone(leftHanded ? "Hand.L" : "Hand.R");
        }

        if (LeftHand == null)
        {
            LeftHand = FindBone(leftHanded ? "Hand.R" : "Hand.L");
        }

        if (RightHand != null)
        {
            RightGrip = EnsureSocket(RightHand, "BatGrip");
        }

        if (LeftHand != null)
        {
            LeftGrip = EnsureSocket(LeftHand, "OffGrip");
        }

        AttachBat();
    }

    public void AttachBat()
    {
        if (Bat == null || RightGrip == null)
        {
            return;
        }

        Vector3 worldScale = Bat.lossyScale;
        Bat.SetParent(RightGrip, true);
        Vector3 parentScale = RightGrip.lossyScale;
        Bat.localScale = new Vector3(
            SafeDiv(worldScale.x, parentScale.x),
            SafeDiv(worldScale.y, parentScale.y),
            SafeDiv(worldScale.z, parentScale.z));
        Vector3 gripScale = RightGrip.lossyScale;
        Bat.localPosition = new Vector3(
            SafeDiv(0.02f, gripScale.x),
            SafeDiv(-0.12f, gripScale.y),
            SafeDiv(0.04f, gripScale.z));
        Bat.localRotation = Quaternion.Euler(12f, 0f, LeftHanded ? 8f : -8f);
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

    static Transform EnsureSocket(Transform hand, string name)
    {
        Transform socket = hand.Find(name);
        if (socket != null)
        {
            return socket;
        }

        GameObject go = new GameObject(name);
        go.transform.SetParent(hand, false);
        return go.transform;
    }

    static float SafeDiv(float value, float divisor)
    {
        return Mathf.Abs(divisor) < 0.0001f ? value : value / divisor;
    }
}
