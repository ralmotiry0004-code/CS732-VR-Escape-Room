
using UnityEngine;

public class DoorInteraction : MonoBehaviour
{
    public Transform player;
    public float interactionDistance = 3f;
    public float openAngle = 90f;

    [Header("Escape Room")]
    public int completedPuzzles = 0;
    public int totalPuzzles = 3;

    private bool isOpen = false;

    public bool IsOpen => isOpen;

    public void ResetDoor()
    {
        completedPuzzles = 0;
        isOpen = false;
        transform.localRotation = Quaternion.identity;
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.E))
        {
            TryOpenDoor();
        }
    }

    public void TryOpenDoor()
    {
        if (completedPuzzles < totalPuzzles)
        {
            Debug.Log("Door Locked! Complete all 3 puzzles.");
            return;
        }

        if (player != null &&
            Vector3.Distance(player.position, transform.position)
            > interactionDistance)
        {
            Debug.Log("Move closer to the door.");
            return;
        }

        isOpen = !isOpen;
        transform.localRotation =
            Quaternion.Euler(0f, isOpen ? openAngle : 0f, 0f);

        Debug.Log("Door opened/closed successfully!");
    }

    public void CompletePuzzle()
    {
        completedPuzzles = Mathf.Min(
            completedPuzzles + 1, totalPuzzles
        );

        Debug.Log("Puzzles completed: " + completedPuzzles);
    }

    [ContextMenu("TEST - Open Door")]
    private void TestOpenDoor()
    {
        // Tests the door without keyboard or headset.
        if (completedPuzzles < totalPuzzles)
        {
            Debug.Log("Door Locked!");
            return;
        }

        isOpen = true;
        transform.localRotation =
            Quaternion.Euler(0f, openAngle, 0f);

        Debug.Log("Door opened successfully!");
    }
}
