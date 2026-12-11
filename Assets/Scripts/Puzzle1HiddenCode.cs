using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Station 1: Hidden Code Keypad and Hinged Clue Box.
/// Player finds three grabbable clues (4, 7, 2), enters 472, opens the clue box,
/// reveals the Color Sequence Clue Card, and marks Puzzle 1 complete.
/// </summary>
public class Puzzle1HiddenCode : MonoBehaviour
{
    [Header("Puzzle Configuration")]
    public string targetCode = "472";
    public int maxDigits = 3;

    [Header("Scene Integration")]
    public PuzzleCompletionTrigger completionTrigger;
    public EscapeRoomScoreManager scoreManager;
    public Transform playerTransform;
    public Transform clueBoxLid;
    public GameObject colorClueCard;

    [Header("Display & Audio")]
    public TMP_Text titleText;
    public TMP_Text codeDisplayText;
    public TMP_Text statusText;
    public AudioSource audioSource;
    public AudioClip clickClip;
    public AudioClip successClip;

    public bool IsSolved { get; private set; }
    public string CurrentInput => currentInput;

    public Action onSolved;
    public Action<string> onStatusMessage;

    private string currentInput = "";

    private void Start()
    {
        RefreshDisplay("Explore the 3 pedestals, grab/rotate clues [R], enter code.", new Color(0.85f, 0.92f, 1f, 1f));
        if (colorClueCard != null && !IsSolved)
            colorClueCard.SetActive(false);
    }

    private void Update()
    {
        if (IsSolved || currentInput.Length == 0 || playerTransform == null)
            return;

        if (Vector3.Distance(playerTransform.position, transform.position) <= 3.5f &&
            (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
        {
            SubmitCode();
        }
    }

    /// <summary>
    /// Handles a keypad button press ("0"-"9", "CLR", "OK").
    /// </summary>
    public void HandleButtonPress(string buttonId)
    {
        if (string.IsNullOrEmpty(buttonId))
            return;

        if (IsSolved)
        {
            SetStatus("Station 1 unlocked! Inspect the Clue Box for Puzzle 2.", new Color(0.45f, 1f, 0.55f, 1f));
            return;
        }

        if (buttonId == "CLR")
        {
            currentInput = "";
            RefreshDisplay("Input cleared. Enter 3-digit code.", new Color(0.85f, 0.92f, 1f, 1f));
            return;
        }

        if (buttonId == "OK")
        {
            SubmitCode();
            return;
        }

        if (buttonId.Length == 1 && char.IsDigit(buttonId[0]))
        {
            if (currentInput.Length < maxDigits)
            {
                currentInput += buttonId;
                if (audioSource != null && clickClip != null)
                    audioSource.PlayOneShot(clickClip);

                string msg = currentInput.Length == maxDigits
                    ? "Press OK to verify code [" + currentInput + "]."
                    : "Entered " + currentInput.Length + "/" + maxDigits + " digits.";
                RefreshDisplay(msg, new Color(0.85f, 0.92f, 1f, 1f));
            }
            else
            {
                SetStatus("Max 3 digits entered. Press OK or CLR.", new Color(1f, 0.85f, 0.35f, 1f));
            }
        }
    }

    /// <summary>
    /// Evaluates the entered 3-digit code against targetCode.
    /// </summary>
    public void SubmitCode()
    {
        if (IsSolved)
            return;

        if (currentInput == targetCode)
        {
            IsSolved = true;
            if (clueBoxLid != null)
                clueBoxLid.localRotation = Quaternion.Euler(-105f, 0f, 0f);

            if (colorClueCard != null)
                colorClueCard.SetActive(true);

            if (audioSource != null && successClip != null)
                audioSource.PlayOneShot(successClip);

            RefreshDisplay("UNLOCKED! Read Color Sequence inside Clue Box ->", new Color(0.35f, 1f, 0.45f, 1f));

            if (completionTrigger != null)
                completionTrigger.MarkCompleted();

            if (scoreManager != null)
                scoreManager.RecordPuzzleSolved(1);

            onSolved?.Invoke();
        }
        else
        {
            string attempted = string.IsNullOrEmpty(currentInput) ? "---" : currentInput;
            currentInput = "";

            if (scoreManager != null)
                scoreManager.RecordMistake("Puzzle 1 Keypad");

            RefreshDisplay("INVALID CODE [" + attempted + "] - TRY AGAIN", new Color(1f, 0.35f, 0.35f, 1f));
        }
    }

    /// <summary>
    /// Resets Station 1 keypad, closes the Clue Box lid, hides the clue card, and resets completion trigger.
    /// </summary>
    public void ResetPuzzle()
    {
        IsSolved = false;
        currentInput = "";

        if (clueBoxLid != null)
            clueBoxLid.localRotation = Quaternion.identity;

        if (colorClueCard != null)
            colorClueCard.SetActive(false);

        if (completionTrigger != null)
            completionTrigger.ResetTrigger();

        RefreshDisplay("Explore the 3 pedestals, grab/rotate clues [R], enter code.", new Color(0.85f, 0.92f, 1f, 1f));
    }

    private void RefreshDisplay(string message, Color statusColor)
    {
        if (titleText != null)
            titleText.text = "STATION 1: HIDDEN CODE";

        if (codeDisplayText != null)
        {
            char d0 = currentInput.Length > 0 ? currentInput[0] : '_';
            char d1 = currentInput.Length > 1 ? currentInput[1] : '_';
            char d2 = currentInput.Length > 2 ? currentInput[2] : '_';
            codeDisplayText.text = "[  " + d0 + "   " + d1 + "   " + d2 + "  ]";
        }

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
}
