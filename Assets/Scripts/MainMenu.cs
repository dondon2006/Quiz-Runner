using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject categoryPanel;
    public GameObject howToPanel;              // the "How to play" screen

    [Header("Character preview")]
    public Transform stage;                    // empty object that holds both characters
    public GameObject[] characters;            // 0 = male, 1 = female
    public string[] characterNames = { "MALE", "FEMALE" };
    public TMP_Text characterNameText;
    public float stageYaw = 0f;                // 0 = faces the camera
    public float stageSwing = 25f;             // how far he turns left and right

    [Header("Difficulty")]
    public Image[] difficultyButtons;          // EASY, NORMAL, HARD (the button Images)
    public TMP_Text difficultyInfoText;

    [Header("Title")]
    public RectTransform title;                // floats up and down

    [Header("Game scene")]
    public string gameSceneName = "Game";      // your game scene's exact name

    static readonly Color[] difficultyColors =
    {
        new Color(0.13f, 0.77f, 0.37f),   // easy: green
        new Color(0.96f, 0.62f, 0.04f),   // normal: orange
        new Color(0.94f, 0.27f, 0.27f)    // hard: red
    };

    static readonly string[] difficultyInfo =
    {
        "Slower runner, 5 lives, more power-ups",
        "Balanced speed, 3 lives",
        "Fast runner, 2 lives, fewer power-ups"
    };

    const string SeenHowToKey = "SeenHowTo";

    int current;
    int difficulty;
    float pop = 1f;
    bool goToCategoriesAfterHowTo;
    Vector2 titleStart;

    void Start()
    {
        Time.timeScale = 1f;
        current = Mathf.Clamp(GameSettings.Character, 0, characters.Length - 1);
        difficulty = Mathf.Clamp(GameSettings.Difficulty, 0, 2);
        if (title != null) titleStart = title.anchoredPosition;

        ShowCharacter();
        ShowDifficulty();
        ShowMain();
    }

    void Update()
    {
        // Esc (or the Android back button) goes back one screen
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (howToPanel != null && howToPanel.activeSelf) CloseHowTo();
            else if (categoryPanel != null && categoryPanel.activeSelf) OnBack();
        }

        if (title != null)
            title.anchoredPosition = titleStart + Vector2.up * Mathf.Sin(Time.time * 1.5f) * 8f;

        if (stage != null)
        {
            // The character turns gently left and right, and pops when you switch
            stage.rotation = Quaternion.Euler(0f, stageYaw + Mathf.Sin(Time.time * 0.8f) * stageSwing, 0f);
            pop = Mathf.MoveTowards(pop, 1f, Time.deltaTime * 4f);
            stage.localScale = Vector3.one * Mathf.LerpUnclamped(0.8f, 1f, EaseOutBack(pop));
        }
    }

    static float EaseOutBack(float x)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        return 1f + c3 * Mathf.Pow(x - 1f, 3f) + c1 * Mathf.Pow(x - 1f, 2f);
    }

    // ---------- Characters ----------

    public void NextCharacter() { ChangeCharacter(1); }
    public void PreviousCharacter() { ChangeCharacter(-1); }

    void ChangeCharacter(int dir)
    {
        current = (current + dir + characters.Length) % characters.Length;
        GameSettings.Character = current;
        pop = 0f;
        ShowCharacter();
    }

    void ShowCharacter()
    {
        for (int i = 0; i < characters.Length; i++)
            if (characters[i] != null) characters[i].SetActive(i == current);

        if (characterNameText != null && current < characterNames.Length)
            characterNameText.text = characterNames[current];
    }

    // ---------- Difficulty ----------

    // The EASY / NORMAL / HARD buttons call this with 0, 1 or 2
    public void SetDifficulty(int index)
    {
        difficulty = Mathf.Clamp(index, 0, 2);
        GameSettings.Difficulty = difficulty;
        ShowDifficulty();
    }

    void ShowDifficulty()
    {
        if (difficultyButtons != null)
        {
            for (int i = 0; i < difficultyButtons.Length && i < difficultyColors.Length; i++)
            {
                if (difficultyButtons[i] == null) continue;
                Color c = difficultyColors[i];
                // The chosen level is bright, the others are dimmed
                difficultyButtons[i].color = (i == difficulty) ? c : new Color(c.r * 0.35f, c.g * 0.35f, c.b * 0.35f, 1f);
            }
        }

        if (difficultyInfoText != null)
            difficultyInfoText.text = difficultyInfo[difficulty];
    }

    // ---------- Panels ----------

    void ShowMain()
    {
        mainPanel.SetActive(true);
        categoryPanel.SetActive(false);
        if (howToPanel != null) howToPanel.SetActive(false);
        if (stage != null) stage.gameObject.SetActive(true);
    }

    void ShowCategories()
    {
        mainPanel.SetActive(false);
        categoryPanel.SetActive(true);
        if (howToPanel != null) howToPanel.SetActive(false);
        if (stage != null) stage.gameObject.SetActive(false);   // so it doesn't show over the cards
        ShowDifficulty();
    }

    public void OnPlay()
    {
        // The first time, show how to play before the categories
        if (howToPanel != null && PlayerPrefs.GetInt(SeenHowToKey, 0) == 0)
        {
            goToCategoriesAfterHowTo = true;
            OpenHowTo();
            return;
        }
        ShowCategories();
    }

    public void OnBack()
    {
        ShowMain();
    }

    // ---------- How to play ----------

    public void OpenHowTo()
    {
        if (howToPanel == null) return;

        PlayerPrefs.SetInt(SeenHowToKey, 1);
        PlayerPrefs.Save();

        mainPanel.SetActive(false);
        categoryPanel.SetActive(false);
        howToPanel.SetActive(true);
        if (stage != null) stage.gameObject.SetActive(false);
    }

    public void CloseHowTo()
    {
        if (howToPanel != null) howToPanel.SetActive(false);

        if (goToCategoriesAfterHowTo)
        {
            goToCategoriesAfterHowTo = false;
            ShowCategories();
        }
        else
        {
            ShowMain();
        }
    }

    // ---------- Start the game ----------

    // Category buttons call this with 0 (Math), 1 (IT) or 2 (General Knowledge)
    public void SelectCategory(int index)
    {
        GameSettings.Category = index;
        GameSettings.Character = current;
        SceneManager.LoadScene(gameSceneName);
    }

    public void OnQuit()
    {
        Application.Quit();
    }
}