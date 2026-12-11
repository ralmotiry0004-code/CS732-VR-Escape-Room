
using UnityEngine;
using TMPro;

public class SelectedObjectDisplay : MonoBehaviour
{
    public TMP_Text nameText;
    public float range = 8f;

    void Update()
    {
        Ray ray = new Ray(transform.position, transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, range))
        {
            nameText.text = "Selected: " + hit.collider.name;
        }
        else
        {
            nameText.text = "Selected: None";
        }
    }
}
