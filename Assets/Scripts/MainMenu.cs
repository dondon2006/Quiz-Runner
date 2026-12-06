using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Panels")]
    public GameObject mainPanel;
    public GameObject categoryPanel;

    [Header("Character preview")]
    public Transform stage;                    // empty object that holds both characters
    public GameObject[] characters;            // 0 = male, 1 = female
    public string[] characterNames = { "MALE", "FEMALE" };
    public TMP_Text characterNameText;

    public float stageYaw = 0f;                // 0 = faces the camera in the new menu
    public float stageSwing = 25f;             // how far he turns left and right

    [Header("Title")]
    public RectTransform title;                // floats up and down

    [Header("Game scene")]
    public string gameSceneName = "SampleScene";   // type your game scene's exact name

    int current;
    float pop = 1f;
    Vector2 titleStart;

    void Start()
    {
        Time.timeScale = 1f;
        current = Mathf.Clamp(GameSettings.Character, 0, characters.Length - 1);
        if (title != null) titleStart = title.anchoredPosition;

        ShowCharacter();
        ShowMain();
    }

    void Update()
    {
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

    // ---------- Panels ----------

    void ShowMain()
    {
        mainPanel.SetActive(true);
        categoryPanel.SetActive(false);
        if (stage != null) stage.gameObject.SetActive(true);
    }

    public void OnPlay()
    {
        mainPanel.SetActive(false);
        categoryPanel.SetActive(true);
        if (stage != null) stage.gameObject.SetActive(false);   // so it doesn't show over the cards
    }

    public void OnBack()
    {
        ShowMain();
    }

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