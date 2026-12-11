
using UnityEngine;
using TMPro;

public class MockRoomGuide : MonoBehaviour
{
    public TMP_InputField questionInput;
    public TMP_Text answerText;
    public TMP_Text statusText;

    [TextArea(3, 6)]
    public string roomContext =
        "The virtual training room contains tables, chairs, " +
        "a wall picture display, lamps, colored cubes, spheres, " +
        "a glowing orb, fire and smoke effects, and imported crates. " +
        "The room also includes interactive objects and a target collection game.";

    public void SendQuestion()
    {
        string question = questionInput.text.Trim();

        if (string.IsNullOrEmpty(question))
        {
            answerText.text = "Please enter a question.";
            if (statusText != null)
                statusText.text = "Empty input.";
            return;
        }

        string q = question.ToLowerInvariant();

        if (q.Contains("swimming pool") ||
            q.Contains("pool") ||
            q.Contains("unknown") ||
            q.Contains("not in the room"))
        {
            answerText.text =
                "I do not have information about that in the provided room context.";

            if (statusText != null)
                statusText.text = "Information not available.";
        }
        else
        {
            answerText.text = roomContext;

            if (statusText != null)
                statusText.text = "Mock response received.";
        }
    }
}
