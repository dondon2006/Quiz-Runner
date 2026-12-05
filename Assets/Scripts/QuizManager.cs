using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[System.Serializable]
public class Question
{
    public string text;
    public string[] choices = new string[3];
    public int correctIndex; // position in the choices list (0, 1, or 2)
}

public class QuizManager : MonoBehaviour
{
    [Header("Question UI")]
    public TMP_Text questionText;
    public TMP_Text questionNumberText;
    public RectTransform questionPanel;
    public Image distanceBar;

    [Header("Score UI")]
    public TMP_Text scoreText;
    public TMP_Text highScoreText;
    public TMP_Text feedbackText;
    public Image flashOverlay;

    [Header("Game Over")]
    public GameObject gameOverPanel;
    public TMP_Text finalScoreText;
    public TMP_Text correctAnswerText;

    [Header("References")]
    public PlayerController player;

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
        new Color(0.95f, 0.35f, 0.35f),
        new Color(0.3f, 0.8f, 0.45f),
        new Color(0.35f, 0.6f, 1f)
    };

    static readonly string[] praise = { "Correct!", "Great!", "Nice!", "Good job!" };

    readonly List<Material>[] laneMats =
    {
        new List<Material>(), new List<Material>(), new List<Material>()
    };

    int score, highScore;
    int lastQuestion = -1;
    int correctLane, chosenLane = -1;
    float startZ, rowZ;
    bool over;
    string correctText = "";
    GameObject currentRow;
    Coroutine feedbackRoutine;

    void Start()
    {
        Time.timeScale = 1f;
        gameOverPanel.SetActive(false);
        if (feedbackText != null) feedbackText.text = "";
        if (flashOverlay != null) flashOverlay.color = new Color(1f, 1f, 1f, 0f);

        highScore = PlayerPrefs.GetInt("HighScore", 0);
        if (questions.Count == 0) AddDefaultQuestions();

        UpdateUI();
        SpawnQuestion();
    }

    void AddDefaultQuestions()
    {
        questions.Add(new Question { text = "Which is a database?", choices = new[] { "PHP", "MySQL", "CSS" }, correctIndex = 1 });
        questions.Add(new Question { text = "HTML is used for?", choices = new[] { "Styling", "Page structure", "Storing data" }, correctIndex = 1 });
        questions.Add(new Question { text = "SQL command to read data?", choices = new[] { "INSERT", "SELECT", "DROP" }, correctIndex = 1 });
        questions.Add(new Question { text = "What does CPU stand for?", choices = new[] { "Central Processing Unit", "Central Program Utility", "Computer Power Unit" }, correctIndex = 0 });
        questions.Add(new Question { text = "How many bits are in a byte?", choices = new[] { "4", "16", "8" }, correctIndex = 2 });
        questions.Add(new Question { text = "Which is an operating system?", choices = new[] { "Linux", "MySQL", "Google Chrome" }, correctIndex = 0 });
        questions.Add(new Question { text = "Which protocol secures websites?", choices = new[] { "HTTP", "FTP", "HTTPS" }, correctIndex = 2 });
        questions.Add(new Question { text = "Which language styles web pages?", choices = new[] { "SQL", "CSS", "PHP" }, correctIndex = 1 });
        questions.Add(new Question { text = "2 + 2 = ?", choices = new[] { "3", "5", "4" }, correctIndex = 2 });
        questions.Add(new Question { text = "Capital of the Philippines?", choices = new[] { "Manila", "Cebu", "Davao" }, correctIndex = 0 });
    }

    void Update()
    {
        if (over || currentRow == null) return;

        // Distance bar fills as you get closer
        if (distanceBar != null)
            distanceBar.fillAmount = Mathf.InverseLerp(startZ, rowZ, player.transform.position.z);

        // The player has reached the gates: which lane are they in?
        if (player.transform.position.z >= rowZ)
        {
            int lane = Mathf.RoundToInt(player.transform.position.x / player.laneDistance) + 1;
            lane = Mathf.Clamp(lane, 0, 2);
            chosenLane = lane;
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
        correctText = q.choices[q.correctIndex];
        questionText.text = q.text;
        if (questionNumberText != null) questionNumberText.text = "Question " + (score + 1);
        if (questionPanel != null) StartCoroutine(PopIn(questionPanel));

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
        startZ = player.transform.position.z;
        rowZ = startZ + spawnDistance;
        for (int i = 0; i < 3; i++) laneMats[i].Clear();

        for (int lane = 0; lane < 3; lane++)
        {
            int choice = order[lane];
            if (choice == q.correctIndex) correctLane = lane;
            BuildGate(lane, (lane - 1) * player.laneDistance, rowZ, q.choices[choice]);
        }
    }

    // A gate: two glowing posts, a hanging board, and a trim light on top
    void BuildGate(int lane, float x, float z, string label)
    {
        float w = player.laneDistance * 0.9f;
        Color c = laneColors[lane];
        Color dark = new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f);

        Transform root = new GameObject("Gate" + lane).transform;
        root.SetParent(currentRow.transform);
        root.position = new Vector3(x, 0f, z);

        AddPart(root, lane, new Vector3(-w / 2f + 0.15f, 2.3f, 0f), new Vector3(0.3f, 4.6f, 0.3f), c, true);
        AddPart(root, lane, new Vector3(w / 2f - 0.15f, 2.3f, 0f), new Vector3(0.3f, 4.6f, 0.3f), c, true);
        AddPart(root, lane, new Vector3(0f, 4.65f, 0f), new Vector3(w, 0.15f, 0.35f), c, true);
        AddPart(root, lane, new Vector3(0f, 3.7f, 0f), new Vector3(w, 1.8f, 0.3f), dark, false);

        GameObject t = new GameObject("Label");
        t.transform.SetParent(root, false);
        t.transform.localPosition = new Vector3(0f, 3.7f, -0.2f);
        TextMeshPro tm = t.AddComponent<TextMeshPro>();
        tm.text = label;
        tm.alignment = TextAlignmentOptions.Center;
        tm.fontStyle = FontStyles.Bold;
        tm.color = Color.white;
        tm.enableAutoSizing = true;
        tm.fontSizeMin = 2;
        tm.fontSizeMax = 12;
        tm.rectTransform.sizeDelta = new Vector2(w * 0.9f, 1.6f);
    }

    void AddPart(Transform root, int lane, Vector3 localPos, Vector3 scale, Color color, bool glow)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(g.GetComponent<Collider>());
        g.transform.SetParent(root, false);
        g.transform.localPosition = localPos;
        g.transform.localScale = scale;

        Material m = g.GetComponent<Renderer>().material;
        m.color = color;
        if (glow)
        {
            m.EnableKeyword("_EMISSION");
            m.SetColor("_EmissionColor", color * 1.5f);   // steady glow
            laneMats[lane].Add(m);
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
            ShowFeedback(PraiseFor(score), new Color(0.4f, 1f, 0.5f));
            UpdateUI();
            Destroy(currentRow);
            SpawnQuestion();
        }
        else
        {
            GameOver();
        }
    }

    string PraiseFor(int s)
    {
        if (s % 10 == 0) return "Unstoppable!";
        if (s % 5 == 0) return "On fire!";
        return praise[Random.Range(0, praise.Length)];
    }

    void GameOver()
    {
        over = true;
        player.isRunning = false;
        Play(wrongSound);
        if (musicSource != null) musicSource.Stop();

        RevealGates();
        StartCoroutine(Flash(new Color(1f, 0.2f, 0.2f), 0.35f));

        if (score > highScore)
        {
            highScore = score;
            PlayerPrefs.SetInt("HighScore", highScore);
            PlayerPrefs.Save();
        }

        UpdateUI();
        if (finalScoreText != null) finalScoreText.text = "Score: " + score;
        if (correctAnswerText != null) correctAnswerText.text = "Correct answer: " + correctText;
        gameOverPanel.SetActive(true);
    }

    // Correct gate turns green, the gate you chose turns red, the rest go gray
    void RevealGates()
    {
        for (int lane = 0; lane < 3; lane++)
        {
            Color c;
            bool strong = true;
            if (lane == correctLane) c = new Color(0.2f, 0.9f, 0.4f);
            else if (lane == chosenLane) c = new Color(0.95f, 0.2f, 0.2f);
            else { c = new Color(0.35f, 0.35f, 0.4f); strong = false; }

            foreach (Material m in laneMats[lane])
            {
                m.color = c;
                m.SetColor("_EmissionColor", c * (strong ? 2f : 0.2f));
            }
        }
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

    // ---------- Animations ----------

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    IEnumerator PopIn(RectTransform rt)
    {
        float t = 0f;
        while (t < 0.3f)
        {
            t += Time.deltaTime;
            rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.6f, 1f, EaseOutBack(Mathf.Clamp01(t / 0.3f)));
            yield return null;
        }
        rt.localScale = Vector3.one;
    }

    void ShowFeedback(string msg, Color color)
    {
        if (feedbackText == null) return;
        if (feedbackRoutine != null) StopCoroutine(feedbackRoutine);
        feedbackRoutine = StartCoroutine(FeedbackRoutine(msg, color));
    }

    IEnumerator FeedbackRoutine(string msg, Color color)
    {
        feedbackText.text = msg;
        RectTransform rt = feedbackText.rectTransform;
        float t = 0f;
        while (t < 1.2f)
        {
            t += Time.deltaTime;
            rt.localScale = Vector3.one * Mathf.LerpUnclamped(0.5f, 1f, EaseOutBack(Mathf.Clamp01(t / 0.2f)));
            color.a = (t < 0.8f) ? 1f : Mathf.InverseLerp(1.2f, 0.8f, t);
            feedbackText.color = color;
            yield return null;
        }
        feedbackText.text = "";
    }

    IEnumerator Flash(Color c, float duration)
    {
        if (flashOverlay == null) yield break;
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            c.a = Mathf.Lerp(0.4f, 0f, t / duration);
            flashOverlay.color = c;
            yield return null;
        }
        c.a = 0f;
        flashOverlay.color = c;
    }

    // ---------- Buttons ----------

    public void Restart()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void GoToMenu()
    {
        SceneManager.LoadScene("MainMenu");
    }
}