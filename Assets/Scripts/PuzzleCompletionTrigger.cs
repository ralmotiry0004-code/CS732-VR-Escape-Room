
using UnityEngine;

public class PuzzleCompletionTrigger : MonoBehaviour
{
    public EscapeRoomProgress progress;
    private bool completed = false;

    public bool IsCompleted => completed;

    public void MarkCompleted()
    {
        if (completed || progress == null)
            return;

        completed = true;
        progress.PuzzleCompleted();
        Debug.Log(gameObject.name + " completed!");
    }

    public void ResetTrigger()
    {
        completed = false;
    }
}
