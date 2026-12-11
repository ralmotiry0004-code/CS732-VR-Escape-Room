
using UnityEngine;

public class DesktopGrab : MonoBehaviour
{
    public float grabRange = 8f;
    public float holdDistance = 2.5f;
    Rigidbody heldBody;
    bool oldKinematic;
    bool oldGravity;

    void Update()
    {
        if (Input.GetMouseButtonDown(1) && heldBody == null)
            TryGrab();

        if (heldBody != null)
        {
            heldBody.transform.position =
                transform.position + transform.forward * holdDistance;

            if (Input.GetMouseButtonUp(1))
                Release();
        }
    }

    void TryGrab()
    {
        Ray ray = new Ray(transform.position, transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, grabRange))
        {
            Rigidbody rb = hit.collider.GetComponentInParent<Rigidbody>();
            if (rb != null)
            {
                heldBody = rb;
                oldKinematic = rb.isKinematic;
                oldGravity = rb.useGravity;
                rb.linearVelocity = Vector3.zero;
                rb.angularVelocity = Vector3.zero;
                rb.useGravity = false;
                rb.isKinematic = true;
            }
        }
    }

    void Release()
    {
        heldBody.useGravity = oldGravity;
        heldBody.isKinematic = oldKinematic;
        heldBody = null;
    }
}
