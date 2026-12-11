
using UnityEngine;

public class FlickerLight : MonoBehaviour
{
    public Light targetLight;
    public float minimumIntensity = 1.2f;
    public float maximumIntensity = 2.4f;
    public float changeSpeed = 8f;

    void Update()
    {
        if (targetLight == null) return;

        float noise = Mathf.PerlinNoise(Time.time * changeSpeed, 0f);

        targetLight.intensity = Mathf.Lerp(
            minimumIntensity, maximumIntensity, noise);
    }
}
