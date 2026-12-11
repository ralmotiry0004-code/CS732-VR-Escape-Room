
using UnityEngine;

public class TargetProximityColor : MonoBehaviour
{
    public Transform player;
    public float proximityDistance = 2f;

    public Color normalColor = Color.white;
    public Color nearColor = Color.green;

    private Renderer targetRenderer;

    void Start()
    {
        targetRenderer = GetComponent<Renderer>();

        if (targetRenderer != null)
            targetRenderer.material.color = normalColor;
    }

    void Update()
    {
        if (player == null || targetRenderer == null)
            return;

        float distance = Vector3.Distance(
            transform.position,
            player.position
        );

        if (distance <= proximityDistance)
            targetRenderer.material.color = nearColor;
        else
            targetRenderer.material.color = normalColor;
    }
}
