
using UnityEngine;
using UnityEngine.UI;

public class DesktopChallengeManager : MonoBehaviour
{
    public Text scoreText;
    public Text timeText;
    public Text statusText;

    public DesktopTarget[] targets;
    public float challengeDuration = 60f;
    public AudioSource collectSound;

    private int score;
    private int currentLevel = 1;
    private float timeLeft;
    private bool running;

    private float bestTimeLevel1 = float.MaxValue;
    private float bestTimeLevel2 = float.MaxValue;

    void Start()
    {
        RestartChallenge();
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.R))
        {
            RestartChallenge();
            return;
        }

        if (!running) return;

        timeLeft -= Time.deltaTime;

        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            running = false;

            if (statusText != null)
                statusText.text = "Time is up! Press Restart.";
        }

        UpdateUI();
    }

    public void CollectTarget(DesktopTarget target)
    {
        if (!running) return;

        score++;

        if (collectSound != null && collectSound.clip != null)
            collectSound.PlayOneShot(collectSound.clip);

        int requiredTargets = currentLevel == 1 ? 5 : 8;

        if (score >= requiredTargets)
        {
            float completionTime =
                (currentLevel == 1 ? challengeDuration : 40f)
                - timeLeft;

            if (currentLevel == 1)
            {
                bestTimeLevel1 = Mathf.Min(
                    bestTimeLevel1, completionTime
                );

                StartLevel2();
                return;
            }
            else
            {
                bestTimeLevel2 = Mathf.Min(
                    bestTimeLevel2, completionTime
                );

                running = false;

                if (statusText != null)
                {
                    statusText.text =
                        "You win Level 2! Time: " +
                        completionTime.ToString("F1") +
                        " s | Best: " +
                        bestTimeLevel2.ToString("F1") + " s";
                }
            }
        }

        UpdateUI();
    }

    void StartLevel2()
    {
        currentLevel = 2;
        score = 0;
        timeLeft = 40f;
        running = true;

        foreach (DesktopTarget target in targets)
        {
            if (target != null)
                target.ResetTarget();
        }

        if (statusText != null)
            statusText.text =
                "Level 2! Collect 8 targets in 40 seconds.";

        UpdateUI();
    }

    public void RestartChallenge()
    {
        currentLevel = 1;
        score = 0;
        timeLeft = challengeDuration;
        running = true;

        for (int i = 0; i < targets.Length; i++)
        {
            if (targets[i] != null)
            {
                targets[i].ResetTarget();

                // Show only five targets in Level 1
                targets[i].gameObject.SetActive(i < 5);
            }
        }

        if (statusText != null)
            statusText.text =
                "Level 1! Collect 5 targets in 60 seconds.";

        UpdateUI();
    }

    void UpdateUI()
    {
        int requiredTargets = currentLevel == 1 ? 5 : 8;

        if (scoreText != null)
            scoreText.text =
                "Level " + currentLevel +
                " | Score: " + score + "/" + requiredTargets;

        if (timeText != null)
            timeText.text =
                "Time: " + Mathf.CeilToInt(timeLeft) + " s";
    }
}
