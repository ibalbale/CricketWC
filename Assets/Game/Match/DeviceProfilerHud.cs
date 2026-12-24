using UnityEngine;
using UnityEngine.Profiling;

public class DeviceProfilerHud : MonoBehaviour
{
    public string Summary { get; private set; } = "";

    float timer;
    int frames;
    float fps;

    void Update()
    {
        frames++;
        timer += Time.unscaledDeltaTime;
        if (timer >= 0.5f)
        {
            fps = frames / timer;
            frames = 0;
            timer = 0f;
            long memory = Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);
            Summary = fps.ToString("0") + " FPS   " + memory + " MB";
        }
    }
}
