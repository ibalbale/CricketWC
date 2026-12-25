using UnityEngine;

public enum CrowdMood
{
    Ambient,
    Cheer,
    Jump,
    Roar
}

public class CrowdBob : MonoBehaviour
{
    Transform[] people;
    Vector3[] rest;
    float[] phase;
    CrowdMood mood = CrowdMood.Ambient;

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

    public void SetReaction(CrowdMood next)
    {
        mood = next;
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

            float speed = mood == CrowdMood.Jump ? 7.4f : mood == CrowdMood.Cheer ? 4.6f : mood == CrowdMood.Roar ? 6.2f : 2.1f;
            float height = mood == CrowdMood.Jump ? 0.28f : mood == CrowdMood.Cheer ? 0.14f : mood == CrowdMood.Roar ? 0.2f : 0.05f;
            float bob = Mathf.Abs(Mathf.Sin(time * speed + phase[i])) * height;
            float wave = mood == CrowdMood.Ambient ? 0f : Mathf.Sin(time * 3.1f + phase[i]) * 0.08f;
            people[i].position = rest[i] + Vector3.up * bob + Vector3.right * wave;
        }
    }
}
