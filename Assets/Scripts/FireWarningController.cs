
using UnityEngine;

public class FireWarningController : MonoBehaviour
{
    public GameObject warningLight;
    public GameObject warningMessage;

    void Start()
    {
        warningLight.SetActive(false);
        warningMessage.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            bool newState = !warningLight.activeSelf;
            warningLight.SetActive(newState);
            warningMessage.SetActive(newState);
        }
    }
}
