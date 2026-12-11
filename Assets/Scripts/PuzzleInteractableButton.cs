using System;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

/// <summary>
/// Interactive 3D button supporting Desktop Left-Click raycasting and VR XRSimpleInteractable triggers.
/// </summary>
public class PuzzleInteractableButton : MonoBehaviour
{
    [Header("Button Identity")]
    public string buttonId;
    public string promptLabel;

    [Header("Visual & Audio Feedback")]
    public Renderer buttonRenderer;
    public Color baseColor = new Color(0.22f, 0.28f, 0.36f, 1f);
    public Color flashColor = Color.white;
    public AudioSource audioSource;
    public AudioClip clickClip;
    public float pressOffset = 0.025f;

    public Action<string> onPressed;

    private XRSimpleInteractable simpleInteractable;
    private Vector3 restLocalPosition;
    private bool restPositionCaptured = false;
    private float flashTimer = 0f;
    private float lastPressTime = -10f;
    private const float PressCooldown = 0.15f;

    private void Awake()
    {
        CaptureRestPose();
        if (buttonRenderer == null)
            buttonRenderer = GetComponent<Renderer>();

        simpleInteractable = GetComponent<XRSimpleInteractable>();
        if (simpleInteractable == null)
            simpleInteractable = gameObject.AddComponent<XRSimpleInteractable>();

        ApplyVisualColor(baseColor);
    }

    private void OnEnable()
    {
        if (simpleInteractable != null)
        {
            simpleInteractable.selectEntered.AddListener(OnXRSelectEntered);
            simpleInteractable.activated.AddListener(OnXRActivated);
        }
    }

    private void OnDisable()
    {
        if (simpleInteractable != null)
        {
            simpleInteractable.selectEntered.RemoveListener(OnXRSelectEntered);
            simpleInteractable.activated.RemoveListener(OnXRActivated);
        }
    }

    private void Update()
    {
        if (flashTimer > 0f)
        {
            flashTimer -= Time.deltaTime;
            if (flashTimer <= 0f)
            {
                flashTimer = 0f;
                if (restPositionCaptured)
                    transform.localPosition = restLocalPosition;
                ApplyVisualColor(baseColor);
            }
        }
    }

    /// <summary>
    /// Stores the initial local position once after spawning/layout.
    /// </summary>
    public void CaptureRestPose()
    {
        if (!restPositionCaptured)
        {
            restLocalPosition = transform.localPosition;
            restPositionCaptured = true;
        }
    }

    /// <summary>
    /// Updates the resting base color of this button.
    /// </summary>
    public void SetBaseColor(Color color)
    {
        baseColor = color;
        if (flashTimer <= 0f)
            ApplyVisualColor(baseColor);
    }

    /// <summary>
    /// Invoked via SendMessage from Member 1's DesktopRayInteractor on Left-Click.
    /// </summary>
    public void OnDesktopSelect()
    {
        TriggerPress();
    }

    private void OnXRSelectEntered(SelectEnterEventArgs args)
    {
        TriggerPress();
    }

    private void OnXRActivated(ActivateEventArgs args)
    {
        TriggerPress();
    }

    /// <summary>
    /// Triggers the button press with debounce, press-in animation, audio, and callback dispatch.
    /// </summary>
    public void TriggerPress()
    {
        float now = Time.unscaledTime;
        if (now - lastPressTime < PressCooldown)
            return;

        lastPressTime = now;
        CaptureRestPose();

        transform.localPosition = restLocalPosition + new Vector3(0f, 0f, pressOffset);
        ApplyVisualColor(flashColor);
        flashTimer = 0.12f;

        if (audioSource != null && clickClip != null)
            audioSource.PlayOneShot(clickClip);

        onPressed?.Invoke(buttonId);
    }

    private void ApplyVisualColor(Color color)
    {
        if (buttonRenderer != null && buttonRenderer.material != null)
            buttonRenderer.material.color = color;
    }
}
