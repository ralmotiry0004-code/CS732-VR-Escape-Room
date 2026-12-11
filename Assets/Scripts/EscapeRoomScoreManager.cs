using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tracks elapsed mission time, solved puzzles, mistake penalties, AI hint deductions,
/// and final score computation for CS 732 Member 2.
/// </summary>
public class EscapeRoomScoreManager : MonoBehaviour
{
    [Header("Scoring Weights")]
    public int pointsPerPuzzle = 300;
    public int maxSpeedBonus = 300;
    public int mistakePenalty = 50;
    public int hintPenalty = 25;
    public bool autoAttachChatHook = true;

    public float ElapsedTime { get; private set; }
    public int PuzzlesSolved { get; private set; }
    public int Mistakes { get; private set; }
    public int HintsUsed { get; private set; }
    public bool IsRunning { get; private set; }
    public bool HasEscaped { get; private set; }
    public string LastEventMessage { get; private set; } = "Mission ready.";

    public int BasePuzzlePoints => PuzzlesSolved * pointsPerPuzzle;
    public int SpeedBonus => HasEscaped ? Mathf.Max(0, maxSpeedBonus - Mathf.FloorToInt(ElapsedTime)) : 0;
    public int CurrentScore => Mathf.Max(0, BasePuzzlePoints + SpeedBonus - (Mistakes * mistakePenalty) - (HintsUsed * hintPenalty));

    public event Action OnStatsChanged;

    private bool chatHookRegistered = false;

    private void Start()
    {
        AttachNonDestructiveChatHook();
    }

    private void Update()
    {
        if (IsRunning && !HasEscaped)
        {
            ElapsedTime += Time.deltaTime;
            OnStatsChanged?.Invoke();
        }
    }

    /// <summary>
    /// Attaches a runtime listener to Member 3's SendButton without modifying ChatPanel in scene YAML.
    /// </summary>
    public void AttachNonDestructiveChatHook()
    {
        if (chatHookRegistered || !autoAttachChatHook)
            return;

        if (GetComponent<EscapeRoomAIHintAssistant>() != null)
        {
            chatHookRegistered = true;
            return;
        }

        GameObject sendBtnObj = GameObject.Find("Canvas/ChatPanel/SendButton");
        if (sendBtnObj != null)
        {
            Button sendBtn = sendBtnObj.GetComponent<Button>();
            if (sendBtn != null)
            {
                sendBtn.onClick.AddListener(RegisterHintUsed);
                chatHookRegistered = true;
            }
        }
    }

    public void StartTimer()
    {
        if (!HasEscaped)
        {
            IsRunning = true;
            OnStatsChanged?.Invoke();
        }
    }

    public void PauseTimer()
    {
        IsRunning = false;
        OnStatsChanged?.Invoke();
    }

    public void RecordPuzzleSolved(int puzzleIndex)
    {
        PuzzlesSolved = Mathf.Clamp(Mathf.Max(PuzzlesSolved + 1, puzzleIndex), 0, 3);
        LastEventMessage = "Puzzle " + puzzleIndex + " completed (+" + pointsPerPuzzle + " pts).";
        OnStatsChanged?.Invoke();
    }

    public void RecordMistake(string context)
    {
        Mistakes++;
        LastEventMessage = "Mistake on " + context + " (-" + mistakePenalty + " pts).";
        OnStatsChanged?.Invoke();
    }

    /// <summary>
    /// Publicly callable by Member 3's AI assistant or via runtime ChatPanel hook.
    /// </summary>
    public void RegisterHintUsed()
    {
        if (HasEscaped)
            return;

        HintsUsed++;
        LastEventMessage = "AI hint consulted (-" + hintPenalty + " pts).";
        OnStatsChanged?.Invoke();
    }

    public void CompleteEscape()
    {
        if (HasEscaped)
            return;

        HasEscaped = true;
        IsRunning = false;
        LastEventMessage = "Escaped! Speed bonus: +" + SpeedBonus + " pts.";
        OnStatsChanged?.Invoke();
    }

    public void ResetStats()
    {
        ElapsedTime = 0f;
        PuzzlesSolved = 0;
        Mistakes = 0;
        HintsUsed = 0;
        IsRunning = false;
        HasEscaped = false;
        LastEventMessage = "Mission reset.";
        OnStatsChanged?.Invoke();
    }

    public static string FormatTime(float seconds)
    {
        int total = Mathf.Max(0, Mathf.FloorToInt(seconds));
        int mins = total / 60;
        int secs = total % 60;
        return mins.ToString("00") + ":" + secs.ToString("00");
    }
}
