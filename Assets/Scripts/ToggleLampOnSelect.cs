
using UnityEngine;

public class ToggleLampOnSelect : MonoBehaviour
{
    public Light targetLight;

    public void OnDesktopSelect()
    {
        if (targetLight != null)
            targetLight.enabled = !targetLight.enabled;
    }
}
