
using UnityEngine;
using TMPro;

public class EscapeRoomProgress : MonoBehaviour
{
    public DoorInteraction exitDoor;
    public TMP_Text progressText;

    void Start()
    {
        UpdateProgress();
    }

    public void PuzzleCompleted()
    {
        if (exitDoor == null) return;

        if (exitDoor.completedPuzzles >= exitDoor.totalPuzzles)
            return;

        exitDoor.CompletePuzzle();
        UpdateProgress();
    }

    public void UpdateProgress()
    {
        if (exitDoor == null || progressText == null)
            return;

        progressText.text = "Puzzles Completed: " +
            exitDoor.completedPuzzles + "/" +
            exitDoor.totalPuzzles;
    }


#if UNITY_EDITOR
    [ContextMenu("Test Complete Puzzle")]
    private void TestCompletePuzzle()
    {
        PuzzleCompleted();
    }

    [ContextMenu("Test Reset Progress")]
    private void TestResetProgress()
    {
        if (exitDoor == null) return;

        exitDoor.completedPuzzles = 0;
        UpdateProgress();
    }
#endif

}
