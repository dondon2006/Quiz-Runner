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

    [Header("Power-ups")]
    public PowerUpSpawner powerUps;
    public TMP_Text powerUpText;
    public float slowDuration = 6f;
    public float slowMultiplier = 0.6f;
    public int doubleCount = 3;

    [Header("Audio (optional)")]
    public AudioSource audioSource;   // sound effects (on GameManager)
    public AudioSource musicSource;   // background music (on Main Camera)
    public AudioClip correctSound;
    public AudioClip wrongSound;

    [Header("Settings")]
    public float spawnDistance = 40f;
    public float speedIncrease = 0.4f;
    public float maxSpeed = 20f;
    readonly List<Question> questions = new List<Question>();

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

    readonly TextMeshPro[] gateLabels = new TextMeshPro[3];
    readonly bool[] crossed = new bool[3];

    int score, highScore;
    int questionsAnswered;
    int lastQuestion = -1;
    int correctLane, chosenLane = -1;
    float startZ, rowZ;
    bool over;
    string correctText = "";
    GameObject currentRow;
    Coroutine feedbackRoutine;

    // Power-up state
    bool hasShield;
    int doubleLeft;
    float slowTimer;

    void Start()
    {
        Time.timeScale = 1f;
        gameOverPanel.SetActive(false);
        if (feedbackText != null) feedbackText.text = "";
        if (flashOverlay != null) flashOverlay.color = new Color(1f, 1f, 1f, 0f);
        if (powerUpText != null) powerUpText.text = "";
        player.speedMultiplier = 1f;

        highScore = PlayerPrefs.GetInt(GameSettings.HighScoreKey, 0);
        LoadQuestions();

        UpdateUI();
        SpawnQuestion();
    }

    void LoadQuestions()
    {
        questions.Clear();
        switch (GameSettings.Category)
        {
            case 1: AddITQuestions(); break;
            case 2: AddGeneralQuestions(); break;
            default: AddMathQuestions(); break;
        }
    }

    // text, three choices, and the position (0, 1 or 2) of the correct one
    void Q(string text, string a, string b, string c, int correct)
    {
        questions.Add(new Question { text = text, choices = new[] { a, b, c }, correctIndex = correct });
    }

    void AddMathQuestions()
    {
        Q("2 + 3 = ?", "4", "5", "6", 1);
        Q("5 + 5 = ?", "10", "11", "9", 0);
        Q("10 - 4 = ?", "5", "6", "7", 1);
        Q("3 x 3 = ?", "6", "9", "12", 1);
        Q("2 x 5 = ?", "7", "12", "10", 2);
        Q("8 + 7 = ?", "14", "15", "16", 1);
        Q("12 - 5 = ?", "7", "8", "6", 0);
        Q("4 x 2 = ?", "6", "8", "10", 1);
        Q("20 / 2 = ?", "10", "5", "40", 0);
        Q("6 + 6 = ?", "10", "12", "14", 1);
        Q("How many sides does a triangle have?", "4", "5", "3", 2);
        Q("Which is the biggest number?", "5", "9", "7", 1);
        Q("How many fingers on one hand?", "4", "6", "5", 2);
        Q("10 + 10 = ?", "20", "100", "15", 0);
        Q("What is half of 10?", "2", "5", "20", 1);
        Q("How many sides does a square have?", "4", "3", "6", 0);
    }

    void AddITQuestions()
    {
        Q("Which device do you use to type?", "Monitor", "Speaker", "Keyboard", 2);
        Q("Which device moves the pointer?", "Mouse", "Keyboard", "Printer", 0);
        Q("Which device shows the screen?", "Mouse", "Monitor", "Scanner", 1);
        Q("Which one is a web browser?", "Chrome", "Word", "Paint", 0);
        Q("What does PC stand for?", "Public Camera", "Personal Computer", "Power Cable", 1);
        Q("Which device prints on paper?", "Speaker", "Webcam", "Printer", 2);
        Q("Which one is a social media app?", "Calculator", "Facebook", "Notepad", 1);
        Q("What do you need to go online?", "Internet", "Paper", "Battery", 0);
        Q("Which shortcut copies?", "Ctrl+V", "Ctrl+C", "Ctrl+Z", 1);
        Q("Which one is a programming language?", "Printer", "Mouse", "Python", 2);
        Q("What does Wi-Fi do?", "Connects to the internet", "Prints paper", "Charges a phone", 0);
        Q("What does AI stand for?", "Apple Internet", "Artificial Intelligence", "Auto Input", 1);
        Q("Where can you save files?", "Speaker", "Hard drive", "Mouse", 1);
        Q("What does HTML make?", "Music", "Paper", "Web pages", 2);
        Q("Which one is an operating system?", "Windows", "Chrome", "Paint", 0);
        Q("Which key starts a new line?", "Shift", "Enter", "Esc", 1);
    }

    void AddGeneralQuestions()
    {
        Q("Capital of the Philippines?", "Manila", "Cebu", "Davao", 0);
        Q("What color is the sky on a clear day?", "Green", "Blue", "Red", 1);
        Q("Which animal says meow?", "Dog", "Cow", "Cat", 2);
        Q("How many days are in a week?", "5", "7", "10", 1);
        Q("What do we call frozen water?", "Ice", "Steam", "Smoke", 0);
        Q("Which fruit is yellow?", "Banana", "Strawberry", "Grapes", 0);
        Q("The Sun is a...", "Planet", "Moon", "Star", 2);
        Q("How many months are in a year?", "10", "12", "14", 1);
        Q("Which animal is the king of the jungle?", "Rabbit", "Lion", "Fish", 1);
        Q("What do bees make?", "Honey", "Milk", "Bread", 0);
        Q("Which planet do we live on?", "Mars", "Jupiter", "Earth", 2);
        Q("National hero of the Philippines?", "Jose Rizal", "Isaac Newton", "Albert Einstein", 0);
        Q("What should we drink every day?", "Oil", "Water", "Paint", 1);
        Q("What color is grass?", "Purple", "Pink", "Green", 2);
        Q("Which one is a vegetable?", "Carrot", "Cake", "Candy", 0);
        Q("How many legs does a dog have?", "2", "4", "6", 1);
    }

    void Update()
    {
        if (over) return;

        UpdateSlow();
        UpdatePowerUpText();

        if (currentRow == null) return;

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
        if (questionNumberText != null) questionNumberText.text = GameSettings.CategoryName + " - Question " + (questionsAnswered + 1);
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
        for (int i = 0; i < 3; i++)
        {
            laneMats[i].Clear();
            gateLabels[i] = null;
            crossed[i] = false;
        }

        for (int lane = 0; lane < 3; lane++)
        {
            int choice = order[lane];
            if (choice == q.correctIndex) correctLane = lane;
            BuildGate(lane, (lane - 1) * player.laneDistance, rowZ, q.choices[choice]);
        }

        // Maybe place a power-up between the player and the gates
        if (powerUps != null) powerUps.SpawnForQuestion(startZ, rowZ);
    }

    // A gate: two glowing posts, a big hanging board, and a trim light on top
    void BuildGate(int lane, float x, float z, string label)
    {
        float w = player.laneDistance * 0.9f;
        Color c = laneColors[lane];
        Color dark = new Color(c.r * 0.22f, c.g * 0.22f, c.b * 0.22f);

        Transform root = new GameObject("Gate" + lane).transform;
        root.SetParent(currentRow.transform);
        root.position = new Vector3(x, 0f, z);

        // Taller posts so the board can be bigger
        AddPart(root, lane, new Vector3(-w / 2f + 0.15f, 2.9f, 0f), new Vector3(0.3f, 5.8f, 0.3f), c, true);
        AddPart(root, lane, new Vector3(w / 2f - 0.15f, 2.9f, 0f), new Vector3(0.3f, 5.8f, 0.3f), c, true);
        AddPart(root, lane, new Vector3(0f, 5.85f, 0f), new Vector3(w, 0.15f, 0.35f), c, true);

        // The board: tall, dark, with a bright frame so the text stands out
        AddPart(root, lane, new Vector3(0f, 4.3f, 0.02f), new Vector3(w, 3.0f, 0.3f), c, true);          // frame
        AddPart(root, lane, new Vector3(0f, 4.3f, -0.02f), new Vector3(w - 0.25f, 2.75f, 0.3f), dark, false);

        GameObject t = new GameObject("Label");
        t.transform.SetParent(root, false);
        t.transform.localPosition = new Vector3(0f, 4.3f, -0.25f);
        TextMeshPro tm = t.AddComponent<TextMeshPro>();
        tm.text = label;
        tm.alignment = TextAlignmentOptions.Center;
        tm.fontStyle = FontStyles.Bold;
        tm.color = Color.white;
        tm.enableAutoSizing = true;
        tm.fontSizeMin = 4;
        tm.fontSizeMax = 40;                  // short answers fill the board
        tm.outlineWidth = 0.22f;              // black outline for contrast
        tm.outlineColor = new Color32(0, 0, 0, 255);
        tm.rectTransform.sizeDelta = new Vector2(w - 0.4f, 2.6f);
        gateLabels[lane] = tm;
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

    // ---------- Power-ups ----------

    // Called by PowerUpSpawner when the player touches one
    public void ApplyPowerUp(PowerUpType type)
    {
        if (over) return;

        Color c = PowerUpSpawner.ColorOf(type);

        switch (type)
        {
            case PowerUpType.Shield:
                hasShield = true;
                ShowFeedback("SHIELD!", c);
                break;

            case PowerUpType.Fifty:
                if (CrossOutOneWrongGate()) ShowFeedback("50/50!", c);
                else ShowFeedback("50/50 (nothing to remove)", c);
                break;

            case PowerUpType.Slow:
                slowTimer = slowDuration;
                player.speedMultiplier = slowMultiplier;
                ShowFeedback("SLOW!", c);
                break;

            case PowerUpType.Double:
                doubleLeft = doubleCount;
                ShowFeedback("x2 POINTS!", c);
                break;
        }
    }

    // Crosses out one wrong gate with an X. Returns false if none are left to remove.
    bool CrossOutOneWrongGate()
    {
        List<int> options = new List<int>();
        for (int lane = 0; lane < 3; lane++)
            if (lane != correctLane && !crossed[lane]) options.Add(lane);

        if (options.Count == 0) return false;

        int pick = options[Random.Range(0, options.Count)];
        crossed[pick] = true;

        Color gray = new Color(0.35f, 0.35f, 0.4f);
        foreach (Material m in laneMats[pick])
        {
            m.color = gray;
            m.SetColor("_EmissionColor", gray * 0.2f);
        }

        if (gateLabels[pick] != null)
        {
            gateLabels[pick].text = "X";
            gateLabels[pick].color = new Color(1f, 0.3f, 0.3f);
        }
        return true;
    }

    void UpdateSlow()
    {
        if (slowTimer <= 0f) return;

        slowTimer -= Time.deltaTime;
        if (slowTimer <= 0f)
        {
            slowTimer = 0f;
            player.speedMultiplier = 1f;
        }
    }

    void UpdatePowerUpText()
    {
        if (powerUpText == null) return;

        string s = "";
        if (hasShield) s += "SHIELD  ";
        if (slowTimer > 0f) s += "SLOW " + Mathf.CeilToInt(slowTimer) + "s  ";
        if (doubleLeft > 0) s += "x2 (" + doubleLeft + ")";
        powerUpText.text = s;
    }

    // ---------- Answers ----------

    public void OnAnswered(bool correct)
    {
        if (over) return;

        if (correct)
        {
            int points = 1;
            if (doubleLeft > 0)
            {
                points = 2;
                doubleLeft--;
            }

            score += points;
            questionsAnswered++;
            player.forwardSpeed = Mathf.Min(player.forwardSpeed + speedIncrease, maxSpeed);
            Play(correctSound);
            ShowFeedback(PraiseFor(questionsAnswered), new Color(0.4f, 1f, 0.5f));
            UpdateUI();
            Destroy(currentRow);
            SpawnQuestion();
        }
        else if (hasShield)
        {
            // The shield forgives this wrong answer. No points, but you keep running.
            hasShield = false;
            Play(wrongSound);
            ShowFeedback("Shield saved you!", new Color(0.2f, 0.9f, 1f));
            StartCoroutine(Flash(new Color(0.2f, 0.9f, 1f), 0.25f));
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
        player.speedMultiplier = 1f;
        Play(wrongSound);
        if (musicSource != null) musicSource.Stop();
        if (powerUpText != null) powerUpText.text = "";

        RevealGates();
        StartCoroutine(Flash(new Color(1f, 0.2f, 0.2f), 0.35f));

        if (score > highScore)
        {
            highScore = score;
            PlayerPrefs.SetInt(GameSettings.HighScoreKey, highScore);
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