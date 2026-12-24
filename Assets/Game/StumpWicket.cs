using UnityEngine;

public class StumpWicket : MonoBehaviour
{
    public BallPrototypeDirector Director;
    public Transform[] Stumps;
    public Transform[] Bails;

    Vector3[] stumpRest;
    Quaternion[] stumpRot;
    Vector3[] bailRest;
    Quaternion[] bailRot;
    bool broken;
    bool armed = true;

    public void SetArmed(bool value)
    {
        armed = value;
    }

    void Start()
    {
        CacheRestPose();
    }

    void CacheRestPose()
    {
        if (Stumps == null || Bails == null)
        {
            return;
        }

        stumpRest = new Vector3[Stumps.Length];
        stumpRot = new Quaternion[Stumps.Length];
        for (int i = 0; i < Stumps.Length; i++)
        {
            stumpRest[i] = Stumps[i].localPosition;
            stumpRot[i] = Stumps[i].localRotation;
        }

        bailRest = new Vector3[Bails.Length];
        bailRot = new Quaternion[Bails.Length];
        for (int i = 0; i < Bails.Length; i++)
        {
            bailRest[i] = Bails[i].localPosition;
            bailRot[i] = Bails[i].localRotation;
        }
    }

    public void ResetWicket()
    {
        if (stumpRest == null || bailRest == null)
        {
            CacheRestPose();
        }

        if (stumpRest == null || bailRest == null)
        {
            return;
        }

        broken = false;
        for (int i = 0; i < Stumps.Length; i++)
        {
            Stumps[i].localPosition = stumpRest[i];
            Stumps[i].localRotation = stumpRot[i];
        }

        for (int i = 0; i < Bails.Length; i++)
        {
            Bails[i].gameObject.SetActive(true);
            Bails[i].localPosition = bailRest[i];
            Bails[i].localRotation = bailRot[i];
        }
    }

    void OnTriggerEnter(Collider other)
    {
        CricketBall ball = other.GetComponent<CricketBall>();
        if (ball == null || broken || !armed)
        {
            return;
        }

        broken = true;
        for (int i = 0; i < Stumps.Length; i++)
        {
            Stumps[i].Rotate(Random.Range(-18f, 18f), 0f, Random.Range(-12f, 12f));
        }

        for (int i = 0; i < Bails.Length; i++)
        {
            Bails[i].position += new Vector3(Random.Range(-0.2f, 0.2f), 0.25f, Random.Range(0.1f, 0.4f));
        }

        if (Director != null)
        {
            Director.NotifyStumpHit(ball);
        }
    }
}
