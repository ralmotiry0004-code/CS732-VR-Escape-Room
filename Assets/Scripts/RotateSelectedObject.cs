
using UnityEngine;

public class RotateSelectedObject : MonoBehaviour
{
    public float range = 8f;

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            Ray ray = new Ray(transform.position, transform.forward);

            if (Physics.Raycast(ray, out RaycastHit hit, range))
            {
                GameObject obj = hit.collider.gameObject;

                if (obj.name == "RedCube" ||
                    obj.name == "MovableCube" ||
                    obj.name == "BlueSphere")
                {
                    obj.transform.Rotate(0f, 45f, 0f);
                }
            }
        }
    }
}
