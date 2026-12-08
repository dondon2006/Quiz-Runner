using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

// Put on an empty object called "PauseManager" in the Game scene.
public class PauseMenu : MonoBehaviour
{
    [Header("UI")]
    public GameObject pausePanel;       // dark panel with Resume / Restart / Home
    public GameObject pauseButton;      // the small pause button during play
    public TMP_Text countdownText;      // optional: shows 3, 2, 1 after Resume

    [Header("References")]
    public QuizManager quiz;
    public PlayerController player;

    [Header("Settings")]
    public int resumeCountdown = 3;     // seconds to get ready after Resume (0 = none)
    public string menuSceneName = "MainMenu";

    bool paused, resuming;

    void Start()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
        if (countdownText != null) countdownText.gameObject.SetActive(false);
    }

    void Update()
    {
        // No pausing once the game is over
        if (quiz != null && quiz.IsOver)
        {
            if (pauseButton != null) pauseButton.SetActive(false);
            return;
        }

        // Esc or P also pauses (and the Android back button sends Esc)
        if (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))
        {
            if (paused) Resume();
            else Pause();
        }
    }

    // Phone: pause automatically when the player leaves the app
    void OnApplicationPause(bool isPaused)
    {
        if (isPaused) Pause();
    }

    public void Pause()
    {
        if (paused || resuming) return;
        if (quiz != null && quiz.IsOver) return;
        if (pausePanel == null) return;

        paused = true;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        if (player != null) player.isRunning = false;   // stops input while paused

        pausePanel.SetActive(true);
        if (pauseButton != null) pauseButton.SetActive(false);
    }

    public void Resume()
    {
        if (!paused || resuming) return;
        StartCoroutine(ResumeRoutine());
    }

    IEnumerator ResumeRoutine()
    {
        resuming = true;
        pausePanel.SetActive(false);
        AudioListener.pause = false;

        // Short countdown so the player is ready (uses real time, since the game is frozen)
        if (countdownText != null && resumeCountdown > 0)
        {
            countdownText.gameObject.SetActive(true);
            for (int i = resumeCountdown; i > 0; i--)
            {
                countdownText.text = i.ToString();
                yield return new WaitForSecondsRealtime(1f);
            }
            countdownText.gameObject.SetActive(false);
        }

        Time.timeScale = 1f;
        if (player != null) player.isRunning = true;
        if (pauseButton != null) pauseButton.SetActive(true);

        paused = false;
        resuming = false;
    }

    public void Restart()
    {
        ResetState();
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void Home()
    {
        ResetState();
        SceneManager.LoadScene(menuSceneName);
    }

    void ResetState()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    void OnDestroy()
    {
        ResetState();
    }
}