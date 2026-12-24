using UnityEngine;

public class CrowdBob : MonoBehaviour
{
    Transform[] people;
    Vector3[] rest;
    float[] phase;

    public void Capture()
    {
        people = new Transform[transform.childCount];
        rest = new Vector3[people.Length];
        phase = new float[people.Length];
        for (int i = 0; i < people.Length; i++)
        {
            people[i] = transform.GetChild(i);
            rest[i] = people[i].position;
            phase[i] = i * 0.37f;
        }
    }

    void LateUpdate()
    {
        if (people == null)
        {
            return;
        }

        float time = Time.time;
        for (int i = 0; i < people.Length; i++)
        {
            if (people[i] == null)
            {
                continue;
            }

            float bob = Mathf.Sin(time * 2.1f + phase[i]) * 0.05f;
            people[i].position = rest[i] + Vector3.up * bob;
        }
    }
}
