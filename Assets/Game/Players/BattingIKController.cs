using UnityEngine;

public class BattingIKController : MonoBehaviour
{
    public BatGripController Grip;
    public float Weight = 0.85f;

    Animator animator;

    void Awake()
    {
        animator = GetComponent<Animator>();
    }

    void OnAnimatorIK(int layerIndex)
    {
        if (animator == null || !animator.isHuman || Grip == null || Grip.Bat == null)
        {
            return;
        }

        AvatarIKGoal goal = Grip.LeftHanded ? AvatarIKGoal.RightHand : AvatarIKGoal.LeftHand;
        animator.SetIKPositionWeight(goal, Weight);
        animator.SetIKRotationWeight(goal, Weight * 0.6f);
        animator.SetIKPosition(goal, Grip.Bat.position + Grip.Bat.up * 0.08f);
        animator.SetIKRotation(goal, Grip.Bat.rotation);
    }
}
