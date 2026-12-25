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
            Rigidbody stumpBody = Stumps[i].GetComponent<Rigidbody>();
            if (stumpBody != null)
            {
                DestroyImmediate(stumpBody);
            }

            Stumps[i].localPosition = stumpRest[i];
            Stumps[i].localRotation = stumpRot[i];
        }

        for (int i = 0; i < Bails.Length; i++)
        {
            Rigidbody bailBody = Bails[i].GetComponent<Rigidbody>();
            if (bailBody != null)
            {
                DestroyImmediate(bailBody);
            }

            Collider bailCollider = Bails[i].GetComponent<Collider>();
            if (bailCollider != null)
            {
                DestroyImmediate(bailCollider);
            }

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
            Rigidbody stumpBody = Stumps[i].GetComponent<Rigidbody>();
            if (stumpBody == null)
            {
                stumpBody = Stumps[i].gameObject.AddComponent<Rigidbody>();
            }

            stumpBody.mass = 0.4f;
            stumpBody.AddTorque(Random.insideUnitSphere * 2.4f, ForceMode.Impulse);
        }

        for (int i = 0; i < Bails.Length; i++)
        {
            Bails[i].gameObject.SetActive(true);
            if (Bails[i].GetComponent<Collider>() == null)
            {
                BoxCollider bailCollider = Bails[i].gameObject.AddComponent<BoxCollider>();
                bailCollider.size = new Vector3(0.12f, 0.04f, 0.04f);
            }

            Rigidbody bailBody = Bails[i].GetComponent<Rigidbody>();
            if (bailBody == null)
            {
                bailBody = Bails[i].gameObject.AddComponent<Rigidbody>();
            }

            bailBody.mass = 0.05f;
            bailBody.AddForce(new Vector3(Random.Range(-0.6f, 0.6f), 1.8f, Random.Range(0.4f, 1.2f)), ForceMode.Impulse);
        }

        if (ball.Body != null)
        {
            ball.Body.linearVelocity = Vector3.Reflect(ball.Body.linearVelocity, Vector3.forward) * 0.42f + Vector3.up * 0.6f;
        }

        if (Director != null)
        {
            Director.NotifyStumpHit(ball);
        }
    }
}
