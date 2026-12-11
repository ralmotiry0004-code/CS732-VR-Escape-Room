
using UnityEngine;

public class FirstPersonController : MonoBehaviour
{
    public float moveSpeed = 4f;
    public float mouseSensitivity = 2f;
    public Transform playerCamera;

    private CharacterController controller;
    private float pitch = 0f;
    private bool uiMode = false;

    void Start()
    {
        controller = GetComponent<CharacterController>();
        SetCursorMode(false);
    }

    void Update()
    {
        // Test if the W key is detected
        if (Input.GetKeyDown(KeyCode.W))
        {
            Debug.Log("W KEY WORKS!");
        }

        // Switch between camera and UI modes
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            uiMode = !uiMode;
            SetCursorMode(uiMode);
        }

        // Player movement using WASD
        float x = Input.GetAxis("Horizontal");
        float z = Input.GetAxis("Vertical");

        Vector3 move = transform.right * x +
                       transform.forward * z;

        if (controller != null)
        {
            controller.SimpleMove(move * moveSpeed);
        }

        // Stop camera rotation while using UI
        if (uiMode || playerCamera == null)
            return;

        // Mouse camera rotation
        float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
        float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;

        transform.Rotate(Vector3.up * mouseX);

        pitch -= mouseY;
        pitch = Mathf.Clamp(pitch, -80f, 80f);

        playerCamera.localRotation =
            Quaternion.Euler(pitch, 0f, 0f);
    }

    void SetCursorMode(bool showCursor)
    {
        Cursor.lockState = showCursor
            ? CursorLockMode.None
            : CursorLockMode.Locked;

        Cursor.visible = showCursor;
    }

    void OnDisable()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }
}
