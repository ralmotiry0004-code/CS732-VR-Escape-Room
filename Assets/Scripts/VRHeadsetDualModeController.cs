using UnityEngine;
using UnityEngine.XR;

/// <summary>
/// Manages seamless switching between Desktop FPS rig (Player) and OpenXR Meta Quest rig
/// (XR Origin (XR Rig)), preventing dual-camera conflicts and keeping door/puzzle proximity
/// tracking aligned with the active player head and rig root.
/// </summary>
public class VRHeadsetDualModeController : MonoBehaviour
{
    public enum LaunchMode
    {
        AutoDetectXR = 0,
        ForceVR = 1,
        ForceDesktop = 2
    }

    [Header("Mode Selection")]
    public LaunchMode launchMode = LaunchMode.AutoDetectXR;
    public KeyCode toggleModeKey = KeyCode.F8;

    [Header("Scene Rigs & Canvases (Auto-resolved if unset)")]
    public GameObject desktopPlayerRig;
    public GameObject xrOriginRig;
    public GameObject legacyInactiveVrRig;
    public Canvas vrWorldCanvas;
    public Camera desktopCamera;
    public Camera xrCamera;

    [Header("Gameplay References")]
    public DoorInteraction exitDoor;
    public Puzzle1HiddenCode station1;
    public EscapeRoomMember2Manager member2Manager;

    public bool IsVRModeActive { get; private set; }
    public Transform ActiveRigRoot { get; private set; }
    public Transform ActiveHeadTransform { get; private set; }

    private bool xrSpawnAligned = false;
    private float autoDetectWatchTimer = 1.5f;

    private void Awake()
    {
        ResolveReferences();
        bool shouldUseVR = DetermineInitialVRMode();
        ApplyMode(shouldUseVR);
    }

    private void Start()
    {
        ResolveReferences();
        ApplyMode(DetermineInitialVRMode());
    }

    private void Update()
    {
        if (launchMode == LaunchMode.AutoDetectXR && autoDetectWatchTimer > 0f)
        {
            autoDetectWatchTimer -= Time.deltaTime;
            if (XRSettings.isDeviceActive && !IsVRModeActive)
            {
                ApplyMode(true);
            }
        }

        if (Input.GetKeyDown(toggleModeKey))
        {
            ToggleMode();
        }
    }

    public void ResolveReferences()
    {
        if (desktopPlayerRig == null)
            desktopPlayerRig = GameObject.Find("Player");

        if (xrOriginRig == null)
            xrOriginRig = GameObject.Find("XR Origin (XR Rig)");

        if (legacyInactiveVrRig == null)
            legacyInactiveVrRig = GameObject.Find("XR Origin (VR)");

        if (vrWorldCanvas == null)
        {
            GameObject cObj = GameObject.Find("VR_Canvas");
            if (cObj != null) vrWorldCanvas = cObj.GetComponent<Canvas>();
        }

        if (desktopCamera == null && desktopPlayerRig != null)
            desktopCamera = desktopPlayerRig.GetComponentInChildren<Camera>(true);

        if (xrCamera == null && xrOriginRig != null)
            xrCamera = xrOriginRig.GetComponentInChildren<Camera>(true);

        if (exitDoor == null)
        {
            GameObject dObj = GameObject.Find("DoorPivot");
            if (dObj != null) exitDoor = dObj.GetComponent<DoorInteraction>();
        }

        if (member2Manager == null)
            member2Manager = GetComponent<EscapeRoomMember2Manager>();

        if (station1 == null && member2Manager != null)
            station1 = member2Manager.Station1;
    }

    public bool DetermineInitialVRMode()
    {
        if (launchMode == LaunchMode.ForceVR)
            return xrOriginRig != null;

        if (launchMode == LaunchMode.ForceDesktop)
            return false;

        return XRSettings.isDeviceActive && xrOriginRig != null;
    }

    public void ToggleMode()
    {
        ApplyMode(!IsVRModeActive);
    }

    /// <summary>
    /// Enables only the selected camera rig (VR OpenXR or Desktop FPS) and rebinds gameplay targets.
    /// </summary>
    public void ApplyMode(bool enableVR)
    {
        ResolveReferences();

        if (legacyInactiveVrRig != null)
            legacyInactiveVrRig.SetActive(false);

        if (enableVR && xrOriginRig == null)
            enableVR = false;

        IsVRModeActive = enableVR;

        if (enableVR)
        {
            if (desktopPlayerRig != null)
                desktopPlayerRig.SetActive(false);

            if (xrOriginRig != null)
            {
                if (!xrSpawnAligned)
                {
                    if (xrOriginRig.transform.position.sqrMagnitude < 0.05f)
                        xrOriginRig.transform.position = new Vector3(0f, 0f, -2.5f);
                    xrSpawnAligned = true;
                }
                xrOriginRig.tag = "Player";
                xrOriginRig.SetActive(true);
            }

            if (desktopCamera != null) desktopCamera.enabled = false;
            if (xrCamera != null) xrCamera.enabled = true;

            ActiveRigRoot = xrOriginRig != null ? xrOriginRig.transform : null;
            ActiveHeadTransform = xrCamera != null ? xrCamera.transform : ActiveRigRoot;

            if (vrWorldCanvas != null && xrCamera != null)
                vrWorldCanvas.worldCamera = xrCamera;

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
        else
        {
            if (xrOriginRig != null)
                xrOriginRig.SetActive(false);

            if (desktopPlayerRig != null)
            {
                desktopPlayerRig.tag = "Player";
                desktopPlayerRig.SetActive(true);
            }

            if (xrCamera != null) xrCamera.enabled = false;
            if (desktopCamera != null) desktopCamera.enabled = true;

            ActiveRigRoot = desktopPlayerRig != null ? desktopPlayerRig.transform : null;
            ActiveHeadTransform = ActiveRigRoot;

            if (vrWorldCanvas != null && desktopCamera != null)
                vrWorldCanvas.worldCamera = desktopCamera;
        }

        // Propagate active head/rig references to proximity & teleport consumers
        if (exitDoor != null && ActiveHeadTransform != null)
            exitDoor.player = ActiveHeadTransform;

        if (station1 != null && ActiveHeadTransform != null)
            station1.playerTransform = ActiveHeadTransform;

        if (member2Manager != null)
        {
            member2Manager.playerTransform = ActiveHeadTransform != null ? ActiveHeadTransform : ActiveRigRoot;
            member2Manager.ActiveRigRoot = ActiveRigRoot;
            member2Manager.SetCrosshairVisible(!enableVR);
            if (member2Manager.Station1 != null && ActiveHeadTransform != null)
                member2Manager.Station1.playerTransform = ActiveHeadTransform;
        }
    }
}
