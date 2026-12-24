using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class ReplayManager : MonoBehaviour
{
    public Transform Ball;
    public Camera Lens;
    public float ReplaySpeed = 0.35f;

    readonly List<Vector3> frames = new List<Vector3>();
    bool recording;
    bool playing;
    int index;
    int angle;
    Vector3 livePosition;

    public bool Playing => playing;

    public void BeginRecord()
    {
        frames.Clear();
        recording = true;
        playing = false;
    }

    public void StopRecord()
    {
        recording = false;
    }

    public void Play(int cameraAngle)
    {
        if (frames.Count < 4 || Ball == null)
        {
            return;
        }

        livePosition = Ball.position;
        playing = true;
        recording = false;
        index = 0;
        angle = cameraAngle;
        Time.timeScale = ReplaySpeed;
    }

    public void Skip()
    {
        if (!playing)
        {
            return;
        }

        playing = false;
        Time.timeScale = 1f;
        if (Ball != null)
        {
            Ball.position = livePosition;
        }
    }

    void LateUpdate()
    {
        if (recording && Ball != null)
        {
            frames.Add(Ball.position);
        }

        if (!playing || Ball == null)
        {
            return;
        }

        Keyboard keyboard = Keyboard.current;
        if (keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.escapeKey.wasPressedThisFrame))
        {
            Skip();
            MatchEvents.RaiseSkip();
            return;
        }

        index += 1;
        if (index >= frames.Count)
        {
            Skip();
            return;
        }

        Ball.position = frames[index];
        if (Lens != null)
        {
            Vector3 ball = frames[index];
            Vector3 offset = angle == 0 ? new Vector3(8f, 4f, 8f) : angle == 1 ? new Vector3(-10f, 12f, -6f) : new Vector3(0.4f, 1.6f, 6f);
            Lens.transform.position = ball + offset;
            Lens.transform.LookAt(ball);
        }
    }
}
