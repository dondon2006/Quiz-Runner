using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

[System.Serializable]
public class Question
{
    public string text;
    public string[] choices = new string[3];
    public int correctIndex; // position in the choices list (0, 1, or 2)
}

public class QuizManager : MonoBehaviour
{
    [Header("References")]
    public PlayerController player;
    public TMP_Text questionText;
    public TMP_Text scoreText;
    public TMP_Text highScoreText;
    public TMP_Text finalScoreText;
    public GameObject gameOverPanel;

    [Header("Audio (optional)")]
    public AudioSource audioSource;   // sound effects (on GameManager)
    public AudioSource musicSource;   // background music (on Main Camera)
    public AudioClip correctSound;
    public AudioClip wrongSound;

    [Header("Settings")]
    public float spawnDistance = 40f;
    public float speedIncrease = 0.4f;
    public float maxSpeed = 20f;
    public List<Question> questions = new List<Question>();

    static readonly Color[] laneColors =
    {
        new Color(0.9f, 0.3f, 0.3f),
        new Color(0.3f, 0.7f, 0.4f),
        new Color(0.3f, 0.5f, 0.9f)
    };

    int score;
    int highScore;
    int lastQuestion = -1;
    int correctLane;
    float rowZ;
    bool over;
    GameObject currentRow;

    void Start()
    {
        Time.timeScale = 1f;
        gameOverPanel.SetActive(false);
        highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (questions.Count == 0) AddDefaultQuestions();
        UpdateUI();
        SpawnQuestion();
    }

    void AddDefaultQuestions()
    {
        questions.Add(new Question { text = "Which is a database?", choices = new[] { "PHP", "MySQL", "CSS" }, correctIndex = 1 });
        questions.Add(new Question { text = "HTML is used for?", choices = new[] { "Styling", "Structure", "Storing data" }, correctIndex = 1 });
        questions.Add(new Question { text = "SQL command to read data?", choices = new[] { "INSERT", "SELECT", "DROP" }, correctIndex = 1 });
        questions.Add(new Question { text = "2 + 2 = ?", choices = new[] { "3", "5", "4" }, correctIndex = 2 });
        questions.Add(new Question { text = "Capital of the Philippines?", choices = new[] { "Manila", "Cebu", "Davao" }, correctIndex = 0 });
    }

    void Update()
    {
        if (over || currentRow == null) return;

        // The player has reached the answer walls: check which lane they are in
        if (player.transform.position.z >= rowZ)
        {
            int lane = Mathf.RoundToInt(player.transform.position.x / player.laneDistance) + 1;
            lane = Mathf.Clamp(lane, 0, 2);
            OnAnswered(lane == correctLane);
        }
    }

    void SpawnQuestion()
    {
        // Pick a question, never the same one twice in a row
        int index;
        do { index = Random.Range(0, questions.Count); }
        while (index == lastQuestion && questions.Count > 1);
        lastQuestion = index;

        Question q = questions[index];
        questionText.text = q.text;

        // Shuffle which lane gets which choice
        int[] order = { 0, 1, 2 };
        for (int i = 2; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            int swap = order[i];
            order[i] = order[j];
            order[j] = swap;
        }

        currentRow = new GameObject("QuestionRow");
        float z = player.transform.position.z + spawnDistance;
        rowZ = z;
        float width = player.laneDistance;

        for (int lane = 0; lane < 3; lane++)
        {
            int choice = order[lane];
            float x = (lane - 1) * width;

            // The wall
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "Answer" + lane;
            wall.transform.SetParent(currentRow.transform);
            wall.transform.position = new Vector3(x, 1.5f, z);
            wall.transform.localScale = new Vector3(width * 0.9f, 3f, 0.5f);
            wall.GetComponent<Collider>().isTrigger = true;
            wall.GetComponent<Renderer>().material.color = laneColors[lane];

            if (choice == q.correctIndex) correctLane = lane;

            // The floating answer text in front of the wall
            GameObject textObj = new GameObject("Choice" + lane);
            textObj.transform.SetParent(currentRow.transform);
            textObj.transform.position = new Vector3(x, 1.5f, z - 0.4f);
            TextMeshPro tm = textObj.AddComponent<TextMeshPro>();
            tm.text = q.choices[choice];
            tm.alignment = TextAlignmentOptions.Center;
            tm.color = Color.white;
            tm.enableAutoSizing = true;
            tm.fontSizeMin = 2;
            tm.fontSizeMax = 8;
            tm.rectTransform.sizeDelta = new Vector2(width * 0.85f, 3f);
        }
    }

    public void OnAnswered(bool correct)
    {
        if (over) return;

        if (correct)
        {
            score++;
            player.forwardSpeed = Mathf.Min(player.forwardSpeed + speedIncrease, maxSpeed);
            Play(correctSound);
            UpdateUI();
            Destroy(currentRow);
            SpawnQuestion();
        }
        else
        {
            GameOver();
        }
    }

    void GameOver()
    {
        over = true;
        player.isRunning = false;
        Play(wrongSound);
        if (musicSource != null) musicSource.Stop();

        if (score > highScore)
        {
            highScore = score;
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.Save();
        }

        UpdateUI();
        if (finalScoreText != null) finalScoreText.text = "Score: " + score;
        gameOverPanel.SetActive(true);
    }

    void UpdateUI()
    {
        scoreText.text = "Score: " + score;
        if (highScoreText != null) highScoreText.text = "Best: " + highScore;
    }

    void Play(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }

    // Button functions
    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}