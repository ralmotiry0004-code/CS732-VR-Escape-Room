
using UnityEngine;

public class VisualEffectsController : MonoBehaviour
{
    public ParticleSystem fireEffect;
    public ParticleSystem smokeEffect;
    public Light fireLight;
    public Light roomLight;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.F))
            ToggleFire();

        if (Input.GetKeyDown(KeyCode.L) && roomLight != null)
            roomLight.enabled = !roomLight.enabled;
    }

    public void ToggleFire()
    {
        bool shouldPlay = fireEffect != null && !fireEffect.isPlaying;

        if (fireEffect != null)
        {
            if (shouldPlay) fireEffect.Play();
            else fireEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (smokeEffect != null)
        {
            if (shouldPlay) smokeEffect.Play();
            else smokeEffect.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        if (fireLight != null)
            fireLight.enabled = shouldPlay;
    }
}
