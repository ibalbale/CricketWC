using UnityEngine;

[DefaultExecutionOrder(320)]
public class CricketPlayerGrounding : MonoBehaviour
{
    public float GroundY = 0f;

    Animator animator;
    CricketPlayerAnimationController animation;
    float plantedRootY;
    bool planted;

    void Awake()
    {
        animator = GetComponent<Animator>();
        animation = GetComponent<CricketPlayerAnimationController>();
    }

    void LateUpdate()
    {
        if (animator != null)
        {
            animator.applyRootMotion = false;
        }

        if (animation != null && animation.State == "dive")
        {
            planted = false;
            return;
        }

        if (transform.parent != null)
        {
            Vector3 local = transform.localPosition;
            transform.localPosition = new Vector3(0f, local.y, 0f);
        }

        if (planted)
        {
            SetRootY(plantedRootY);
            return;
        }

        float soleY = LowestSoleY();
        if (float.IsInfinity(soleY))
        {
            return;
        }

        float delta = GroundY - soleY;
        if (Mathf.Abs(delta) > 0.6f)
        {
            return;
        }

        SetRootY(transform.position.y + delta);
        plantedRootY = transform.position.y;
        planted = true;
    }

    void SetRootY(float y)
    {
        Vector3 position = transform.position;
        position.y = y;
        transform.position = position;
    }

    float LowestSoleY()
    {
        float toeY = float.PositiveInfinity;
        float footY = float.PositiveInfinity;
        Transform toesL = FindBone("Toes.L");
        Transform toesR = FindBone("Toes.R");
        Transform footL = FindBone("Foot.L");
        Transform footR = FindBone("Foot.R");
        if (toesL != null)
        {
            toeY = Mathf.Min(toeY, toesL.position.y);
        }

        if (toesR != null)
        {
            toeY = Mathf.Min(toeY, toesR.position.y);
        }

        if (footL != null)
        {
            footY = Mathf.Min(footY, footL.position.y);
        }

        if (footR != null)
        {
            footY = Mathf.Min(footY, footR.position.y);
        }

        if (!float.IsInfinity(toeY))
        {
            return toeY - 0.04f;
        }

        if (!float.IsInfinity(footY))
        {
            return footY - 0.10f;
        }

        return float.PositiveInfinity;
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
