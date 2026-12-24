using UnityEngine;

public class BatHitRelay : MonoBehaviour
{
    public BatSwing Swing;

    void OnTriggerEnter(Collider other)
    {
        if (Swing != null)
        {
            Swing.NotifyTrigger(other);
        }
    }
}
