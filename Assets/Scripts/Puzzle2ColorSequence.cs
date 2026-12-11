using System;
using TMPro;
using UnityEngine;

/// <summary>
/// Station 2: Color Sequence Puzzle.
/// Requires Puzzle 1 to be solved first, then validates the 4-step sequence:
/// Blue (1) -> Red (0) -> Green (2) -> Yellow (3).
/// </summary>
public class Puzzle2ColorSequence : MonoBehaviour
{
    public const int ColorRed = 0;
    public const int ColorBlue = 1;
    public const int ColorGreen = 2;
    public const int ColorYellow = 3;

    [Header("Dependencies & Trigger")]
    public Puzzle1HiddenCode puzzle1;
    public PuzzleCompletionTrigger completionTrigger;
    public EscapeRoomScoreManager scoreManager;

    [Header("Expected Order (Blue, Red, Green, Yellow)")]
    public int[] expectedSequence = new int[] { ColorBlue, ColorRed, ColorGreen, ColorYellow };

    [Header("Visuals & Audio")]
    public Renderer[] stepBulbs;
    public TMP_Text titleText;
    public TMP_Text sequenceDisplayText;
    public TMP_Text statusText;
    public AudioSource audioSource;
    public AudioClip clickClip;
    public AudioClip successClip;

    public bool IsSolved { get; private set; }
    public int CurrentStep { get; private set; }

    public Action onSolved;
    public Action<string> onStatusMessage;

    private static readonly Color DimBulbColor = new Color(0.22f, 0.24f, 0.28f, 1f);
    private static readonly string[] ColorNames = { "RED", "BLUE", "GREEN", "YELLOW" };
    private static readonly Color[] SwitchColors =
    {
        new Color(0.92f, 0.20f, 0.20f, 1f),
        new Color(0.18f, 0.52f, 0.96f, 1f),
        new Color(0.18f, 0.82f, 0.36f, 1f),
        new Color(0.95f, 0.82f, 0.16f, 1f)
    };

    private void Start()
    {
        ResetVisualBulbs();
        RefreshDisplay("LOCKED until Puzzle 1 (Hidden Code) is solved.", new Color(1f, 0.78f, 0.35f, 1f));
    }

    /// <summary>
    /// Handles pressing one of the 4 colored switches ("0"/"RED", "1"/"BLUE", "2"/"GREEN", "3"/"YELLOW").
    /// </summary>
    public void HandleColorButtonPress(string buttonId)
    {
        if (IsSolved)
        {
            SetStatus("Station 2 solved! Proceed to Station 3 (Logic Terminal).", new Color(0.35f, 1f, 0.45f, 1f));
            return;
        }

        if (puzzle1 != null && !puzzle1.IsSolved)
        {
            SetStatus("LOCKED: Solve Puzzle 1 (Hidden Code) first!", new Color(1f, 0.75f, 0.30f, 1f));
            return;
        }

        int colorIdx = ParseColorId(buttonId);
        if (colorIdx < 0 || expectedSequence == null || expectedSequence.Length == 0)
            return;

        if (colorIdx == expectedSequence[CurrentStep])
        {
            if (stepBulbs != null && CurrentStep < stepBulbs.Length && stepBulbs[CurrentStep] != null)
            {
                if (stepBulbs[CurrentStep].material != null)
                    stepBulbs[CurrentStep].material.color = SwitchColors[colorIdx];
            }

            CurrentStep++;

            if (CurrentStep >= expectedSequence.Length)
            {
                IsSolved = true;
                if (audioSource != null && successClip != null)
                    audioSource.PlayOneShot(successClip);

                RefreshDisplay("PUZZLE 2 SOLVED! Proceed to Logic Terminal ->", new Color(0.35f, 1f, 0.45f, 1f));

                if (completionTrigger != null)
                    completionTrigger.MarkCompleted();

                if (scoreManager != null)
                    scoreManager.RecordPuzzleSolved(2);

                onSolved?.Invoke();
            }
            else
            {
                if (audioSource != null && clickClip != null)
                    audioSource.PlayOneShot(clickClip);

                RefreshDisplay("Sequence Progress: " + CurrentStep + "/" + expectedSequence.Length, new Color(0.55f, 0.90f, 1f, 1f));
            }
        }
        else
        {
            CurrentStep = 0;
            ResetVisualBulbs();

            if (scoreManager != null)
                scoreManager.RecordMistake("Puzzle 2 Color Sequence");

            RefreshDisplay("WRONG ORDER! Sequence reset (0/4) — Check Clue Box", new Color(1f, 0.35f, 0.35f, 1f));
        }
    }

    /// <summary>
    /// Called when Puzzle 1 completes to update Station 2 screen to ready state.
    /// </summary>
    public void NotifyUnlocked()
    {
        if (!IsSolved)
            RefreshDisplay("UNLOCKED! Enter 4-color sequence from Clue Box.", new Color(0.85f, 0.92f, 1f, 1f));
    }

    public void ResetPuzzle()
    {
        IsSolved = false;
        CurrentStep = 0;
        ResetVisualBulbs();

        if (completionTrigger != null)
            completionTrigger.ResetTrigger();

        RefreshDisplay("LOCKED until Puzzle 1 (Hidden Code) is solved.", new Color(1f, 0.78f, 0.35f, 1f));
    }

    private void ResetVisualBulbs()
    {
        if (stepBulbs == null) return;
        for (int i = 0; i < stepBulbs.Length; i++)
        {
            if (stepBulbs[i] != null && stepBulbs[i].material != null)
                stepBulbs[i].material.color = DimBulbColor;
        }
    }

    private void RefreshDisplay(string message, Color statusColor)
    {
        if (titleText != null)
            titleText.text = "STATION 2: COLOR SEQUENCE";

        if (sequenceDisplayText != null)
        {
            int total = expectedSequence != null ? expectedSequence.Length : 4;
            string slots = "";
            for (int i = 0; i < total; i++)
            {
                if (i > 0) slots += "  ->  ";
                if (i < CurrentStep)
                    slots += ColorNames[expectedSequence[i]];
                else
                    slots += "[ ? ]";
            }
            sequenceDisplayText.text = slots;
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

    private static int ParseColorId(string id)
    {
        if (string.IsNullOrEmpty(id)) return -1;
        string clean = id.Trim().ToUpperInvariant();
        if (clean == "0" || clean == "RED") return ColorRed;
        if (clean == "1" || clean == "BLUE") return ColorBlue;
        if (clean == "2" || clean == "GREEN") return ColorGreen;
        if (clean == "3" || clean == "YELLOW") return ColorYellow;
        return -1;
    }
}
