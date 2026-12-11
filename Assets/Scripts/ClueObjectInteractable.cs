using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Grabbable and rotatable clue prop supporting Desktop Right-Click grab, [R] inspect rotation,
/// [T] pedestal reset, Desktop Left-Click inspection, and VR XRGrabInteractable.
/// </summary>
public class ClueObjectInteractable : MonoBehaviour
{
    [Header("Clue Metadata")]
    public string clueTitle = "Clue Object";
    public string hiddenDigit = "";
    [TextArea]
    public string inspectionHint = "Hold Right-Click + [R] to rotate and inspect.";
    public float inspectRange = 5.5f;

    public Action<string, string> onInspected;
    public Action<string> onRotated;

    private Vector3 initialWorldPosition;
    private Quaternion initialWorldRotation;
    private bool initialPoseCaptured = false;

    private Rigidbody cachedRigidbody;
    private XRGrabInteractable grabInteractable;

    public Vector3 InitialWorldPosition => initialWorldPosition;
    public Quaternion InitialWorldRotation => initialWorldRotation;

    private void Awake()
    {
        EnsurePhysicsAndXR();
        CaptureInitialPose();
    }

    private void OnEnable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.AddListener(OnXRGrabbed);
        }
    }

    private void OnDisable()
    {
        if (grabInteractable != null)
        {
            grabInteractable.selectEntered.RemoveListener(OnXRGrabbed);
        }
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.T))
        {
            ResetToPedestal();
            return;
        }

        if (Input.GetKeyDown(KeyCode.R) && IsTargetedOrHeld())
        {
            RotateForInspection();
        }
    }

    /// <summary>
    /// Ensures Rigidbody, Collider, and XRGrabInteractable exist on the clue prop.
    /// </summary>
    public void EnsurePhysicsAndXR()
    {
        if (GetComponent<Collider>() == null)
            gameObject.AddComponent<BoxCollider>();

        cachedRigidbody = GetComponent<Rigidbody>();
        if (cachedRigidbody == null)
            cachedRigidbody = gameObject.AddComponent<Rigidbody>();

        cachedRigidbody.mass = 1.2f;
        cachedRigidbody.useGravity = true;
        cachedRigidbody.isKinematic = false;
        cachedRigidbody.interpolation = RigidbodyInterpolation.Interpolate;
        cachedRigidbody.collisionDetectionMode = CollisionDetectionMode.Continuous;

        grabInteractable = GetComponent<XRGrabInteractable>();
        if (grabInteractable == null)
            grabInteractable = gameObject.AddComponent<XRGrabInteractable>();
    }

    /// <summary>
    /// Captures the starting world pose so [T] or mission restart returns the prop cleanly.
    /// </summary>
    public void CaptureInitialPose()
    {
        initialWorldPosition = transform.position;
        initialWorldRotation = transform.rotation;
        initialPoseCaptured = true;
    }

    /// <summary>
    /// Called by DesktopRayInteractor on Left-Click to display inspection feedback.
    /// </summary>
    public void OnDesktopSelect()
    {
        onInspected?.Invoke(clueTitle, inspectionHint);
    }

    private void OnXRGrabbed(SelectEnterEventArgs args)
    {
        onInspected?.Invoke(clueTitle, inspectionHint);
    }

    /// <summary>
    /// Rotates the prop to expose hidden underside/rear markings during inspection.
    /// </summary>
    public void RotateForInspection()
    {
        transform.Rotate(35f, 45f, 0f, Space.Self);
        onRotated?.Invoke(clueTitle);
        onInspected?.Invoke(clueTitle, inspectionHint);
    }

    /// <summary>
    /// Restores the clue prop to its pedestal and clears rigidbody velocity.
    /// </summary>
    public void ResetToPedestal()
    {
        if (!initialPoseCaptured)
            CaptureInitialPose();

        transform.position = initialWorldPosition;
        transform.rotation = initialWorldRotation;

        if (cachedRigidbody != null && !cachedRigidbody.isKinematic)
        {
            cachedRigidbody.linearVelocity = Vector3.zero;
            cachedRigidbody.angularVelocity = Vector3.zero;
        }
    }

    private bool IsTargetedOrHeld()
    {
        if (grabInteractable != null && grabInteractable.isSelected)
            return true;

        Camera cam = Camera.main;
        if (cam == null)
            return false;

        // Check if held close in front of the desktop camera via DesktopGrab.
        if (cachedRigidbody != null && cachedRigidbody.isKinematic &&
            Vector3.Distance(cam.transform.position, transform.position) <= inspectRange)
        {
            return true;
        }

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        if (Physics.Raycast(ray, out RaycastHit hit, inspectRange))
        {
            return hit.collider != null &&
                   (hit.collider.gameObject == gameObject || hit.collider.transform.IsChildOf(transform));
        }

        return false;
    }
}
