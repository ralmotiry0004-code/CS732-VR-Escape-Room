using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UI;

/// <summary>
/// Member 3 AI Hint Assistant connecting Canvas/ChatPanel and the 3D VR AI Kiosk
/// to a local Ollama LLM server with an automatic progress-aware offline fallback
/// and strict out-of-context refusal guard.
/// </summary>
public class EscapeRoomAIHintAssistant : MonoBehaviour
{
    [Header("Desktop ChatPanel UI (Auto-resolved if unset)")]
    public TMP_InputField questionInput;
    public TMP_Text answerText;
    public TMP_Text statusText;
    public Button sendButton;

    [Header("VR World-Space Kiosk UI (Auto-bound by Manager)")]
    public TMP_Text vrQuestionText;
    public TMP_Text vrAnswerText;
    public TMP_Text vrStatusText;

    [Header("Local Ollama LLM Settings (No Hardcoded API Keys)")]
    public string backendUrl = "http://localhost:11434/api/generate";
    public string modelName = "llama3.2:1b";
    public int requestTimeoutSeconds = 4;
    public bool allowLiveOllama = true;
    public bool useOfflineFallbackOnly = false;
    public bool simulateServerUnavailable = false;

    [Header("Room Dependencies")]
    public EscapeRoomMember2Manager member2Manager;
    public EscapeRoomScoreManager scoreManager;

    [Serializable]
    public class OllamaRequest
    {
        public string model;
        public string prompt;
        public bool stream;
    }

    [Serializable]
    public class OllamaResponse
    {
        public string response;
        public bool done;
    }

    public bool IsWaiting { get; private set; }
    public string LastQuestion { get; private set; } = "";
    public string LastAnswer { get; private set; } = "";
    public string LastStatus { get; private set; } = "Ready";
    public string LastResponseSource { get; private set; } = "Ready";

    public event Action<string, string, string> onResponseUpdated;

    private bool sendButtonBound = false;

    private void Awake()
    {
        ResolveReferences();
    }

    private void Start()
    {
        ResolveReferences();
        BindChatButton();

        if (scoreManager != null)
            scoreManager.autoAttachChatHook = false;

        SetOutputs(
            "Ask a question or press a VR Quick-Ask button for a non-spoiler clue hint.",
            "Ready (Local Ollama + Offline Fallback)",
            "Ready"
        );
    }

    /// <summary>
    /// Resolves ChatPanel UI and escape room controllers safely by name or hierarchy path.
    /// </summary>
    public void ResolveReferences()
    {
        if (member2Manager == null)
            member2Manager = GetComponent<EscapeRoomMember2Manager>();

        if (scoreManager == null)
            scoreManager = GetComponent<EscapeRoomScoreManager>();

        if (questionInput == null)
        {
            GameObject qObj = GameObject.Find("Canvas/ChatPanel/QuestionInput");
            if (qObj != null) questionInput = qObj.GetComponent<TMP_InputField>();
        }

        if (answerText == null)
        {
            GameObject aObj = GameObject.Find("Canvas/ChatPanel/AnswerText");
            if (aObj != null) answerText = aObj.GetComponent<TMP_Text>();
        }

        if (statusText == null)
        {
            GameObject sObj = GameObject.Find("Canvas/ChatPanel/StatusText");
            if (sObj != null) statusText = sObj.GetComponent<TMP_Text>();
        }

        if (sendButton == null)
        {
            GameObject bObj = GameObject.Find("Canvas/ChatPanel/SendButton");
            if (bObj != null) sendButton = bObj.GetComponent<Button>();
        }
    }

    /// <summary>
    /// Binds SendButton safely without breaking Member 3's original ChatPanel layout.
    /// </summary>
    public void BindChatButton()
    {
        if (sendButtonBound || sendButton == null)
            return;

        sendButton.onClick.RemoveListener(SendQuestion);
        sendButton.onClick.AddListener(SendQuestion);
        sendButtonBound = true;
    }

    /// <summary>
    /// Invoked by Desktop ChatPanel SendButton.
    /// </summary>
    public void SendQuestion()
    {
        ResolveReferences();
        string raw = questionInput != null ? questionInput.text : "";
        AskQuestionText(raw);
    }

    /// <summary>
    /// Invoked by VR 3D Kiosk Quick-Ask buttons without needing a keyboard.
    /// </summary>
    public void AskPresetQuestion(string presetId)
    {
        string question;
        switch (presetId)
        {
            case "P1_HINT":
                question = "Give me a hint for Puzzle 1 clues and keypad.";
                break;
            case "P2_HINT":
                question = "Give me a hint for Puzzle 2 color sequence.";
                break;
            case "P3_HINT":
                question = "Give me a hint for Puzzle 3 logic terminal.";
                break;
            case "STATUS":
            default:
                question = "What is my current room status and next objective?";
                break;
        }

        if (questionInput != null)
            questionInput.text = question;

        AskQuestionText(question);
    }

    /// <summary>
    /// Validates user input, queries local Ollama if available, or switches to offline fallback.
    /// </summary>
    public void AskQuestionText(string rawQuestion)
    {
        ResolveReferences();
        if (IsWaiting)
            return;

        string question = rawQuestion == null ? "" : rawQuestion.Trim();
        LastQuestion = question;

        if (vrQuestionText != null)
            vrQuestionText.text = string.IsNullOrEmpty(question) ? "Ask via VR Quick Buttons" : "Q: " + question;

        if (string.IsNullOrEmpty(question))
        {
            SetOutputs("Please enter a question.", "Empty input.", "Empty Input");
            return;
        }

        if (scoreManager != null)
            scoreManager.RegisterHintUsed();

        bool shouldTryOllama =
            allowLiveOllama &&
            !useOfflineFallbackOnly &&
            !simulateServerUnavailable &&
            Application.platform != RuntimePlatform.Android;

        if (!shouldTryOllama)
        {
            ApplyOfflineFallback(question, simulateServerUnavailable
                ? "Offline Fallback (LLM unreachable)"
                : "Offline Fallback (Local Ready)");
            return;
        }

        StartCoroutine(SendRequestCoroutine(question));
    }

    /// <summary>
    /// Builds a grounded prompt reflecting the player's live puzzle state without revealing direct solutions.
    /// </summary>
    public string BuildGroundedPrompt(string question)
    {
        string stateSummary = BuildLiveRoomContextSummary();
        return
            "You are an AI Escape Room Hint Assistant in Unity.\n" +
            "Rules:\n" +
            "1. Use ONLY the live escape room state and rules provided below.\n" +
            "2. Give subtle, encouraging hints that guide the player without directly giving away the exact numeric code, color order, or answer token unless already solved.\n" +
            "3. Keep answers concise (1 to 3 short sentences).\n" +
            "4. If the question asks about anything outside the escape room state or unsupported facts, respond with EXACTLY: " +
            "'I do not have information about that in the provided room context.'\n\n" +
            "Live Room State:\n" + stateSummary +
            "\n\nPlayer Question:\n" + question +
            "\n\nAnswer:";
    }

    /// <summary>
    /// Generates a deterministic, context-aware response when Ollama is offline or unavailable.
    /// Also enforces strict refusal on off-topic or unsupported questions.
    /// </summary>
    public string GenerateOfflineFallbackResponse(string question, out string sourceTag)
    {
        sourceTag = "Offline Fallback";
        if (string.IsNullOrWhiteSpace(question))
        {
            sourceTag = "Empty Input";
            return "Please enter a question.";
        }

        string q = question.ToLowerInvariant();
        bool s1 = member2Manager != null && member2Manager.Station1 != null && member2Manager.Station1.IsSolved;
        bool s2 = member2Manager != null && member2Manager.Station2 != null && member2Manager.Station2.IsSolved;
        bool s3 = member2Manager != null && member2Manager.Station3 != null && member2Manager.Station3.IsSolved;
        bool escaped = member2Manager != null && member2Manager.ScoreManager != null && member2Manager.ScoreManager.HasEscaped;
        int solvedCount = (s1 ? 1 : 0) + (s2 ? 1 : 0) + (s3 ? 1 : 0);

        if (ContainsAny(q, "puzzle 1", "station 1", "clue", "digit", "code", "keypad", "pedestal", "crate", "cylinder", "tablet", "rotate"))
        {
            if (s1)
            {
                return "Puzzle 1 is complete and the wooden Clue Box beside the Left Wall is open. Check the Clue Card inside to prepare for Station 2 on the Back Wall.";
            }
            return "For Station 1, inspect the three clue props on pedestals near the walls (crate, cylinder, tablet). Grab and rotate them ([RMB]+[R] on Desktop or Grab in VR) to read their hidden digits in pedestal order (#1, #2, #3), then enter the code on the Left Wall Keypad and press OK.";
        }

        if (ContainsAny(q, "puzzle 2", "station 2", "color", "sequence", "switch", "clue box", "card", "blue", "red", "green", "yellow"))
        {
            if (!s1)
            {
                return "Station 2 on the Back Wall stays locked until Station 1 is solved. Unlock the Left Wall Keypad first so the Clue Box beside it opens.";
            }
            if (s2)
            {
                return "Puzzle 2 is complete! Proceed to the Right Wall Console to tackle Station 3 (Logic Terminal).";
            }
            return "Station 2 is unlocked on the Back Wall. Read the four-color order on the Clue Card inside the open Clue Box next to Station 1, then trigger the Colored Switches on Station 2 in that exact order.";
        }

        if (ContainsAny(q, "puzzle 3", "station 3", "logic", "terminal", "math", "pattern", "number", "option", "token", "30", "42", "2, 6"))
        {
            if (!s2)
            {
                return "Station 3 on the Right Wall remains locked until Stations 1 and 2 are solved. Complete the Back Wall Color Sequence first.";
            }
            if (s3)
            {
                return "Puzzle 3 is already solved and all three exit locks are released. Walk up to the Front Wall Exit Door to escape.";
            }
            return "On the Right Wall Logic Terminal, compare the gaps between consecutive terms in 2, 6, 12, 20, 30 (+4, +6, +8, +10). Add the next step (+12) to 30 and choose the matching button.";
        }

        if (ContainsAny(q, "door", "exit", "escape", "lock", "bulb"))
        {
            if (solvedCount < 3)
            {
                return "The Exit Door on the Front Wall remains locked (" + solvedCount + "/3 green locks). Complete all three stations before opening it.";
            }
            return "All 3/3 locks are green! Approach the Front Wall Exit Door and press [E] on Desktop or press 'OPEN EXIT DOOR' in VR, then step out to finish.";
        }

        if (ContainsAny(q, "control", "vr", "headset", "quest", "move", "walk", "score", "point", "penalty", "mistake", "f8", "f5", "tab", "button", "grab"))
        {
            return "Controls: Desktop uses WASD, Mouse ([Tab] cursor), [RMB]+[R] to inspect clues, and Left-Click or [E]; Meta Quest VR uses thumbstick locomotion and controller ray trigger. Scoring gives +300 per puzzle, up to +300 speed bonus, -50 per mistake, and -25 per hint.";
        }

        if (ContainsAny(q, "hint", "help", "next", "where", "what", "status", "room", "puzzle", "objective", "stuck", "progress", "start", "guide"))
        {
            if (escaped)
            {
                return "You have already escaped the room! Review your final score panel or press [F5] / Restart Mission to play again.";
            }
            if (!s1)
            {
                return "Current Objective (0/3 solved): Start with Station 1 on the Left Wall. Collect the 3 hidden digits from the corner pedestal props (grab + rotate) and enter them on the keypad.";
            }
            if (!s2)
            {
                return "Current Objective (1/3 solved): Station 1 opened the adjacent Clue Box. Read its Clue Card and enter that 4-color sequence on the Back Wall Console (Station 2).";
            }
            if (!s3)
            {
                return "Current Objective (2/3 solved): Station 3 (Logic Terminal on the Right Wall) is active. Look at the quadratic increment pattern (+4, +6, +8, +10...) to select the next term.";
            }
            return "Current Objective (3/3 solved): All locks are green. Head to the Front Wall Exit Door and press [E] (Desktop) or the VR Door Button to escape.";
        }

        sourceTag = "Off-Topic Guard";
        return "I do not have information about that in the provided room context. Ask about the clues, Stations 1-3, VR/Desktop controls, score rules, or the Exit Door.";
    }

    public string BuildLiveRoomContextSummary()
    {
        bool s1 = member2Manager != null && member2Manager.Station1 != null && member2Manager.Station1.IsSolved;
        bool s2 = member2Manager != null && member2Manager.Station2 != null && member2Manager.Station2.IsSolved;
        bool s3 = member2Manager != null && member2Manager.Station3 != null && member2Manager.Station3.IsSolved;
        int solved = (s1 ? 1 : 0) + (s2 ? 1 : 0) + (s3 ? 1 : 0);

        return
            "Project: AI Escape Room - The Three Secrets (Unity 6.3 + OpenXR VR & Desktop).\n" +
            "Room Layout: Left Wall = Station 1 Hidden Code Keypad + hinged Clue Box; Room corners = 3 grabbable clue pedestals (crate #1, cylinder #2, tablet #3 with hidden underside digits); " +
            "Back Wall = Station 2 Color Sequence (4 colored switches unlocked after Station 1); Right Wall = Station 3 Logic Terminal (sequence 2, 6, 12, 20, 30, [?]); " +
            "Front Wall = Exit Door with 3 Lock Bulbs (opens with [E] or VR Door Button at 3/3) and Front-Right VR AI Kiosk.\n" +
            "Live Progress: " + solved + "/3 solved. Station 1=" + (s1 ? "Solved" : "Unsolved") +
            ", Station 2=" + (s2 ? "Solved" : "Unsolved") +
            ", Station 3=" + (s3 ? "Solved" : "Unsolved") + ".\n" +
            "Scoring: +300 per puzzle, speed bonus max +300, -50 per mistake, -25 per hint.";
    }

    private IEnumerator SendRequestCoroutine(string question)
    {
        IsWaiting = true;
        SetOutputs("Thinking...", "Querying local Ollama (" + modelName + ")...", "Waiting");

        OllamaRequest payload = new OllamaRequest
        {
            model = modelName,
            prompt = BuildGroundedPrompt(question),
            stream = false
        };

        byte[] body = Encoding.UTF8.GetBytes(JsonUtility.ToJson(payload));

        using (UnityWebRequest request = new UnityWebRequest(backendUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.timeout = Mathf.Max(2, requestTimeoutSeconds);

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                IsWaiting = false;
                ApplyOfflineFallback(question, "Offline Fallback (Ollama offline: " + request.error + ")");
                yield break;
            }

            try
            {
                OllamaResponse parsed = JsonUtility.FromJson<OllamaResponse>(request.downloadHandler.text);
                if (parsed == null || string.IsNullOrWhiteSpace(parsed.response))
                {
                    IsWaiting = false;
                    ApplyOfflineFallback(question, "Offline Fallback (Empty LLM output)");
                    yield break;
                }

                string clean = parsed.response.Trim();
                bool refused = clean.IndexOf("do not have information about that", StringComparison.OrdinalIgnoreCase) >= 0;
                IsWaiting = false;
                SetOutputs(clean, "Live LLM response received (" + modelName + ").", refused ? "Off-Topic Guard" : "Live LLM");
            }
            catch (Exception)
            {
                IsWaiting = false;
                ApplyOfflineFallback(question, "Offline Fallback (Invalid JSON response)");
            }
        }
    }

    private void ApplyOfflineFallback(string question, string fallbackStatusPrefix)
    {
        string sourceTag;
        string response = GenerateOfflineFallbackResponse(question, out sourceTag);
        string statusMsg = sourceTag == "Off-Topic Guard"
            ? "Off-Topic Guard: Outside room context."
            : fallbackStatusPrefix;
        SetOutputs(response, statusMsg, sourceTag);
    }

    private void SetOutputs(string answer, string status, string sourceTag)
    {
        LastAnswer = answer;
        LastStatus = status;
        LastResponseSource = sourceTag;

        if (answerText != null) answerText.text = answer;
        if (statusText != null) statusText.text = status;
        if (vrAnswerText != null) vrAnswerText.text = answer;
        if (vrStatusText != null) vrStatusText.text = status;

        onResponseUpdated?.Invoke(LastQuestion, answer, status);
    }

    private static bool ContainsAny(string haystack, params string[] needles)
    {
        for (int i = 0; i < needles.Length; i++)
        {
            if (haystack.Contains(needles[i]))
                return true;
        }
        return false;
    }
}
