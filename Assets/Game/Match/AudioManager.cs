using UnityEngine;

public class AudioManager : MonoBehaviour
{
    AudioSource crowd;
    AudioSource sting;
    float crowdTarget = 0.12f;

    public string LastCommentary { get; private set; } = "The field is set.";

    public void Build()
    {
        crowd = gameObject.AddComponent<AudioSource>();
        crowd.loop = true;
        crowd.playOnAwake = false;
        crowd.spatialBlend = 0f;
        crowd.clip = MakeNoise("CrowdBed", 2.4f, 0.18f);
        crowd.volume = 0.12f;
        crowd.Play();

        sting = gameObject.AddComponent<AudioSource>();
        sting.playOnAwake = false;
        sting.spatialBlend = 0f;
    }

    public void BeginDelivery() { LastCommentary = ""; }

    public void SetCrowdIntensity(float intensity)
    {
        crowdTarget = Mathf.Clamp(intensity, 0.08f, 0.55f);
    }

    public void PlayBoundary(bool six)
    {
        LastCommentary = six ? "That is a huge six. The crowd is on its feet." : "Four runs. Timed to the rope.";
        PlayTone(six ? 520f : 420f, six ? 0.45f : 0.32f, six ? 0.45f : 0.32f);
        SetCrowdIntensity(six ? 0.52f : 0.4f);
    }

    public void PlayWicket()
    {
        LastCommentary = "Bowled. The batter has to go.";
        PlayTone(180f, 0.5f, 0.4f);
        SetCrowdIntensity(0.48f);
    }

    public void PlayAppeal()
    {
        LastCommentary = "The fielders close in.";
        SetCrowdIntensity(0.28f);
    }

    void Update()
    {
        if (crowd != null)
        {
            crowd.volume = Mathf.Lerp(crowd.volume, crowdTarget, Time.deltaTime * 1.6f);
            crowdTarget = Mathf.Lerp(crowdTarget, 0.12f, Time.deltaTime * 0.25f);
        }
    }

    void PlayTone(float frequency, float seconds, float volume)
    {
        if (sting == null)
        {
            return;
        }

        sting.PlayOneShot(MakeTone("Sting", frequency, seconds, volume));
    }

    static AudioClip MakeTone(string name, float frequency, float seconds, float volume)
    {
        int samples = Mathf.CeilToInt(44100 * seconds);
        float[] data = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            float t = i / 44100f;
            float envelope = 1f - t / seconds;
            data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * envelope * volume;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, 44100, false);
        clip.SetData(data, 0);
        return clip;
    }

    static AudioClip MakeNoise(string name, float seconds, float volume)
    {
        int samples = Mathf.CeilToInt(44100 * seconds);
        float[] data = new float[samples];
        float last = 0f;
        for (int i = 0; i < samples; i++)
        {
            last = Mathf.Lerp(last, Random.Range(-1f, 1f), 0.08f);
            data[i] = last * volume;
        }

        AudioClip clip = AudioClip.Create(name, samples, 1, 44100, false);
        clip.SetData(data, 0);
        return clip;
    }
}
