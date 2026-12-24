using UnityEngine;
using UnityEngine.InputSystem;

public class CameraManager : MonoBehaviour
{
    public MatchCameraDirector Gameplay;
    public Transform Ball;
    public Transform Batter;
    public Transform Bowler;
    public float TransitionSpeed = 6f;

    Camera lens;
    string sequence = "";
    float until;
    bool cinematic;

    public bool Cinematic => cinematic;

    void Awake()
    {
        lens = GetComponent<Camera>();
    }

    public void PlayBoundary(bool lofted)
    {
        sequence = lofted ? "aerial" : "follow";
        until = Time.time + 2.4f;
        cinematic = true;
        if (Gameplay != null)
        {
            Gameplay.enabled = false;
        }
    }

    public void PlayWicket()
    {
        sequence = "wicket";
        until = Time.time + 2.8f;
        cinematic = true;
        if (Gameplay != null)
        {
            Gameplay.enabled = false;
        }
    }

    public void PlayWalkOff(Transform target)
    {
        Batter = target != null ? target : Batter;
        sequence = "walkoff";
        until = Time.time + 3.2f;
        cinematic = true;
        if (Gameplay != null)
        {
            Gameplay.enabled = false;
        }
    }

    public void PlayIncoming(Transform target)
    {
        Batter = target != null ? target : Batter;
        sequence = "incoming";
        until = Time.time + 3.2f;
        cinematic = true;
        if (Gameplay != null)
        {
            Gameplay.enabled = false;
        }
    }

    public void Restore()
    {
        cinematic = false;
        sequence = "";
        Time.timeScale = 1f;
        if (Gameplay != null)
        {
            Gameplay.enabled = true;
            Gameplay.SetMode(MatchCameraMode.Broadcast);
        }
    }

    void LateUpdate()
    {
        Keyboard keyboard = Keyboard.current;
        if (cinematic && keyboard != null && (keyboard.escapeKey.wasPressedThisFrame || keyboard.spaceKey.wasPressedThisFrame))
        {
            Restore();
            MatchEvents.RaiseSkip();
            return;
        }

        if (!cinematic)
        {
            return;
        }

        if (Time.time > until)
        {
            Restore();
            return;
        }

        Vector3 focus = Ball != null ? Ball.position : Vector3.zero;
        Vector3 desired = focus + new Vector3(6f, 3.5f, 7f);
        if (sequence == "aerial" && Ball != null)
        {
            desired = Ball.position + new Vector3(0f, 14f, 8f);
            focus = Ball.position;
        }
        else if (sequence == "wicket" && Bowler != null)
        {
            focus = Bowler.position + Vector3.up * 1.4f;
            desired = focus + new Vector3(1.8f, 0.6f, 2.4f);
        }
        else if ((sequence == "walkoff" || sequence == "incoming") && Batter != null)
        {
            focus = Batter.position + Vector3.up * 1.4f;
            desired = focus + new Vector3(2.2f, 1.1f, 3.2f);
        }
        else if (Ball != null)
        {
            focus = Ball.position;
            desired = Ball.position + new Vector3(7f, 4f, 6f);
        }

        transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-TransitionSpeed * Time.deltaTime));
        transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(focus - transform.position), 1f - Mathf.Exp(-TransitionSpeed * Time.deltaTime));
        if (lens != null)
        {
            lens.fieldOfView = sequence == "aerial" ? 50f : 42f;
        }
    }
}
