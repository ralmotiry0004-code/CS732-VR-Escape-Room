using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Station 3: Security Logic Terminal.
/// Requires Puzzle 2 to be solved first, then presents a sequential difference logic challenge:
/// 2, 6, 12, 20, 30, [?] -> Option [C] 42 (index 2).
/// </summary>
public class Puzzle3LogicTerminal : MonoBehaviour
{
    [Header("Dependencies & Trigger")]
    public Puzzle2ColorSequence puzzle2;
    public PuzzleCompletionTrigger completionTrigger;
    public EscapeRoomScoreManager scoreManager;

    [Header("Challenge Configuration")]
    public int correctOptionIndex = 2; // [C] 42

    [Header("Display & Audio")]
    public TMP_Text titleText;
    public TMP_Text promptText;
    public TMP_Text statusText;
    public AudioSource audioSource;
    public AudioClip clickClip;
    public AudioClip successClip;

    public bool IsSolved { get; private set; }

    public Action onSolved;
    public Action<string> onStatusMessage;

    private const string DefaultPrompt =
        "SECURITY LOGIC CHALLENGE:\n" +
        "Sequence:   2 ,  6 ,  12 ,  20 ,  30 ,  [ ? ]\n" +
        "Hint: consecutive differences increase by +2 (+4, +6, +8, +10...)\n" +
        "Select the next valid token below:";

    private void Start()
    {
        RefreshDisplay("LOCKED until Puzzle 2 (Color Sequence) is solved.", new Color(1f, 0.78f, 0.35f, 1f));
    }

    /// <summary>
    /// Handles pressing one of the 4 option buttons ("0"/"A", "1"/"B", "2"/"C", "3"/"D").
    /// </summary>
    public void HandleOptionPress(string buttonId)
    {
        if (IsSolved)
        {
            SetStatus("FINAL LOCK RELEASED! Walk to Exit Door & Press [E].", new Color(0.35f, 1f, 0.45f, 1f));
            return;
        }

        if (puzzle2 != null && !puzzle2.IsSolved)
        {
            SetStatus("LOCKED: Solve Puzzle 2 (Color Sequence) first!", new Color(1f, 0.75f, 0.30f, 1f));
            return;
        }

        int optionIdx = ParseOptionId(buttonId);
        if (optionIdx < 0)
            return;

        if (optionIdx == correctOptionIndex)
        {
            IsSolved = true;
            if (audioSource != null && successClip != null)
                audioSource.PlayOneShot(successClip);

            RefreshDisplay("FINAL LOCK RELEASED! Go to Exit Door & Press [E]", new Color(0.35f, 1f, 0.45f, 1f));

            if (completionTrigger != null)
                completionTrigger.MarkCompleted();

            if (scoreManager != null)
                scoreManager.RecordPuzzleSolved(3);

            onSolved?.Invoke();
        }
        else
        {
            if (audioSource != null && clickClip != null)
                audioSource.PlayOneShot(clickClip);

            if (scoreManager != null)
                scoreManager.RecordMistake("Puzzle 3 Logic Terminal");

            SetStatus("ACCESS DENIED — Recalculate pattern differences!", new Color(1f, 0.35f, 0.35f, 1f));
        }
    }

    public void NotifyUnlocked()
    {
        if (!IsSolved)
            RefreshDisplay("TERMINAL ACTIVE: Select the correct next number.", new Color(0.85f, 0.92f, 1f, 1f));
    }

    public void ResetPuzzle()
    {
        IsSolved = false;
        if (completionTrigger != null)
            completionTrigger.ResetTrigger();

        RefreshDisplay("LOCKED until Puzzle 2 (Color Sequence) is solved.", new Color(1f, 0.78f, 0.35f, 1f));
    }

    private void RefreshDisplay(string message, Color statusColor)
    {
        if (titleText != null)
            titleText.text = "STATION 3: LOGIC TERMINAL";

        if (promptText != null)
            promptText.text = DefaultPrompt;

        SetStatus(message, statusColor);
    }

    private void SetStatus(string message, Color color)
    {
        if (statusText != null)
        {
            statusText.text = message;
            statusText.color = color;
        }
        onStatusMessage?.Invoke(message);
    }

    private static int ParseOptionId(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        string clean = id.Trim().ToUpperInvariant();
        if (clean == "0" || clean == "A") return 0;
        if (clean == "1" || clean == "B") return 1;
        if (clean == "2" || clean == "C") return 2;
        if (clean == "3" || clean == "D") return 3;
        return -1;
    }
}
