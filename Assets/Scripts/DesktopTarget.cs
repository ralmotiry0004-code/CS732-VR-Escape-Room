
using UnityEngine;

public class DesktopTarget : MonoBehaviour
{
    public DesktopChallengeManager manager;
    private bool collected = false;

    void OnTriggerEnter(Collider other)
    {
        if (collected) return;

        if (other.CompareTag("Player"))
        {
            if (manager != null)
            {
                collected = true;

                // Hide the target before notifying the manager
                gameObject.SetActive(false);

                // Manager may start Level 2 and reset all targets
                manager.CollectTarget(this);
            }
        }
    }

    public void ResetTarget()
    {
        collected = false;
        gameObject.SetActive(true);
    }
}
