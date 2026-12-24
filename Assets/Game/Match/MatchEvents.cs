using System;
using UnityEngine;

public static class MatchEvents
{
    public static event Action<int, string> BoundaryScored;
    public static event Action<string, string> WicketTaken;
    public static event Action<string> DeliveryFinished;
    public static event Action ShotPlayed;
    public static event Action<string> PresentationRequested;
    public static event Action PresentationSkipped;

    public static void RaiseBoundary(int runs, string kind)
    {
        BoundaryScored?.Invoke(runs, kind);
    }

    public static void RaiseWicket(string kind, string batterName)
    {
        WicketTaken?.Invoke(kind, batterName);
    }

    public static void RaiseDeliveryFinished(string outcome)
    {
        DeliveryFinished?.Invoke(outcome);
    }

    public static void RaiseShotPlayed()
    {
        ShotPlayed?.Invoke();
    }

    public static void RaisePresentation(string label)
    {
        PresentationRequested?.Invoke(label);
    }

    public static void RaiseSkip()
    {
        PresentationSkipped?.Invoke();
    }

    public static void Clear()
    {
        BoundaryScored = null;
        WicketTaken = null;
        DeliveryFinished = null;
        ShotPlayed = null;
        PresentationRequested = null;
        PresentationSkipped = null;
    }
}
