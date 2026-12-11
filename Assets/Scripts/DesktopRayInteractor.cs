
using UnityEngine;

public class DesktopRayInteractor : MonoBehaviour
{
    public float range = 8f;
    public Color highlightColor = Color.yellow;

    public int selectionCount = 0;

    private Renderer currentRenderer;
    private Material currentMaterial;
    private Color originalColor;
    private GameObject target;

    void Update()
    {
        RestoreHighlight();
        target = null;

        Ray ray = new Ray(transform.position, transform.forward);

        if (Physics.Raycast(ray, out RaycastHit hit, range))
        {
            target = hit.collider.gameObject;

            currentRenderer = target.GetComponent<Renderer>();

            if (currentRenderer != null)
            {
                currentMaterial = currentRenderer.material;
                originalColor = currentMaterial.color;
                currentMaterial.color = highlightColor;
            }
        }

        if (target != null && Input.GetMouseButtonDown(0))
        {
            Debug.Log("Selected: " + target.name);

            selectionCount++;

            Debug.Log("Total Selections: " + selectionCount);

            target.SendMessage(
                "OnDesktopSelect",
                SendMessageOptions.DontRequireReceiver
            );
        }
    }

    void RestoreHighlight()
    {
        if (currentMaterial != null)
        {
            currentMaterial.color = originalColor;
        }

        currentRenderer = null;
        currentMaterial = null;
    }

    void OnDisable()
    {
        RestoreHighlight();
    }
}
