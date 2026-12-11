
using System;
using System.Collections;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Networking;

public class RoomGuideClient : MonoBehaviour
{
    [Header("Assign in Inspector")]
    public TMP_InputField questionInput;
    public TMP_Text answerText;
    public TMP_Text statusText;

    [Header("Local Ollama LLM")]
    public string backendUrl = "http://localhost:11434/api/generate";
    public string modelName = "llama3.2:1b";

    [TextArea(3, 6)]
    public string roomContext =
        "This virtual training room contains tables, chairs, " +
        "a wall picture display, lamps, colored cubes, spheres, " +
        "a glowing orb, fire and smoke effects, and imported crates. " +
        "The room includes interactive objects and a target collection game. " +
        "L toggles the room light; F toggles the fire effect.";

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

    private bool isWaiting = false;

    public void SendQuestion()
    {
        if (questionInput == null || answerText == null)
        {
            SetStatus("UI references are missing.");
            return;
        }

        if (isWaiting)
            return;

        string question = questionInput.text.Trim();

        if (string.IsNullOrEmpty(question))
        {
            answerText.text = "Please enter a question.";
            SetStatus("Empty input.");
            return;
        }

        StartCoroutine(SendRequest(question));
    }

    private IEnumerator SendRequest(string question)
    {
        isWaiting = true;
        answerText.text = "Thinking...";
        SetStatus("Waiting for LLM response...");

        string prompt =
            "You are a helpful assistant inside a Unity virtual room.\n" +
            "Use only explicitly stated facts in the room description.\n" +
            "Never assume an object is absent just because it is not mentioned.\n" +
            "If an object or detail is not mentioned, say exactly: " +
            "'I do not have information about that in the provided room context.'\n" +
            "Do not invent room objects, features, or actions.\n" +
            "Keep answers short (1-3 sentences).\n\n" +
            "Room description:\n" + roomContext +
            "\n\nUser question:\n" + question +
            "\n\nAnswer:";

        OllamaRequest payload = new OllamaRequest
        {
            model = modelName,
            prompt = prompt,
            stream = false
        };

        byte[] body = Encoding.UTF8.GetBytes(
            JsonUtility.ToJson(payload));

        using (UnityWebRequest request =
            new UnityWebRequest(backendUrl, "POST"))
        {
            request.uploadHandler = new UploadHandlerRaw(body);
            request.downloadHandler = new DownloadHandlerBuffer();

            request.SetRequestHeader(
                "Content-Type", "application/json");

            request.timeout = 120;

            yield return request.SendWebRequest();

            if (request.result != UnityWebRequest.Result.Success)
            {
                answerText.text =
                    "Could not connect to the local LLM.";

                SetStatus("Connection error: " + request.error);
                isWaiting = false;
                yield break;
            }

            try
            {
                OllamaResponse result =
                    JsonUtility.FromJson<OllamaResponse>(
                        request.downloadHandler.text);

                if (result == null ||
                    string.IsNullOrWhiteSpace(result.response))
                {
                    answerText.text =
                        "The LLM returned an empty response.";

                    SetStatus("Empty LLM response.");
                }
                else
                {
                    answerText.text = result.response.Trim();
                    SetStatus("Live LLM response received.");
                }
            }
            catch (Exception)
            {
                answerText.text =
                    "Could not read the LLM response.";

                SetStatus("Invalid response format.");
            }
        }

        isWaiting = false;
    }

    private void SetStatus(string message)
    {
        if (statusText != null)
            statusText.text = message;
    }
}
