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

// One set of numbers per difficulty level (you can edit them on GameManager)
[System.Serializable]
public class DifficultyPreset
{
    public string name = "Normal";
    public float startSpeed = 8f;        // runner speed at the start
    public float speedIncrease = 0.3f;   // speed added after each correct answer
    public float maxSpeed = 16f;
    public float spawnDistance = 45f;    // how far ahead the gates appear (bigger = more time)
    public int lives = 3;
    [Range(0f, 1f)] public float powerUpChance = 0.7f;

    public DifficultyPreset() { }

    public DifficultyPreset(string name, float startSpeed, float speedIncrease, float maxSpeed,
                            float spawnDistance, int lives, float powerUpChance)
    {
        this.name = name;
        this.startSpeed = startSpeed;
        this.speedIncrease = speedIncrease;
        this.maxSpeed = maxSpeed;
        this.spawnDistance = spawnDistance;
        this.lives = lives;
        this.powerUpChance = powerUpChance;
    }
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

    [Header("Difficulty (0 = Easy, 1 = Normal, 2 = Hard)")]
    public DifficultyPreset[] presets =
    {
        new DifficultyPreset("Easy",   6f,  0.15f, 10f, 60f, 5, 0.9f),
        new DifficultyPreset("Normal", 8f,  0.30f, 16f, 45f, 3, 0.7f),
        new DifficultyPreset("Hard",   10f, 0.50f, 20f, 35f, 2, 0.5f)
    };

    [Header("Lives")]
    public int startingLives = 3;
    public TMP_Text livesText;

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
    public AudioClip shieldSound;     // power-up pickup sounds
    public AudioClip fiftySound;
    public AudioClip slowSound;
    public AudioClip doubleSound;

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
    readonly List<int> deck = new List<int>();   // questions left to ask before any repeats
    readonly HashSet<int> seen = new HashSet<int>();   // questions already asked (saved between games)
    int correctLane, chosenLane = -1;
    float startZ, rowZ;
    bool over;
    string correctText = "";
    GameObject currentRow;
    Coroutine feedbackRoutine;

    int lives;

    // True once the game has ended (used by the pause menu)
    public bool IsOver { get { return over; } }

    // Power-up state
    bool hasShield;
    int doubleLeft;
    float slowTimer;

    void ApplyDifficulty()
    {
        if (presets == null || presets.Length == 0) return;

        DifficultyPreset d = presets[Mathf.Clamp(GameSettings.Difficulty, 0, presets.Length - 1)];
        player.forwardSpeed = d.startSpeed;
        speedIncrease = d.speedIncrease;
        maxSpeed = d.maxSpeed;
        spawnDistance = d.spawnDistance;
        startingLives = d.lives;
        if (powerUps != null) powerUps.spawnChance = d.powerUpChance;
    }

    void Start()
    {
        Time.timeScale = 1f;
        ApplyDifficulty();
        gameOverPanel.SetActive(false);
        if (feedbackText != null) feedbackText.text = "";
        if (flashOverlay != null) flashOverlay.color = new Color(1f, 1f, 1f, 0f);
        if (powerUpText != null) powerUpText.text = "";
        player.speedMultiplier = 1f;
        if (musicSource != null) musicSource.mute = GameSettings.MusicMuted;
        lives = startingLives;
        UpdateLivesUI();

        highScore = PlayerPrefs.GetInt(GameSettings.HighScoreKey, 0);
        LoadQuestions();
        LoadSeen();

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
        Q("7 + 2 = ?", "8", "9", "10", 1);
        Q("9 - 3 = ?", "6", "5", "7", 0);
        Q("5 x 3 = ?", "10", "15", "20", 1);
        Q("6 x 2 = ?", "12", "10", "14", 0);
        Q("15 - 5 = ?", "5", "10", "20", 1);
        Q("4 + 4 = ?", "8", "6", "10", 0);
        Q("3 + 9 = ?", "11", "12", "13", 1);
        Q("18 / 2 = ?", "9", "8", "6", 0);
        Q("7 - 7 = ?", "0", "1", "7", 0);
        Q("1 x 9 = ?", "1", "9", "10", 1);
        Q("30 + 20 = ?", "40", "50", "60", 1);
        Q("100 - 50 = ?", "40", "60", "50", 2);
        Q("How many sides does a rectangle have?", "4", "3", "5", 0);
        Q("Which is the smallest number?", "8", "2", "5", 1);
        Q("How many minutes are in an hour?", "30", "60", "100", 1);
        Q("What is double 4?", "6", "8", "10", 1);
        Q("What comes after 9?", "8", "10", "11", 1);
        Q("What comes before 5?", "4", "6", "3", 0);
        Q("Count by 2s: 2, 4, 6, ?", "7", "8", "9", 1);
        Q("Count by 5s: 5, 10, 15, ?", "20", "25", "18", 0);
        Q("How many corners does a triangle have?", "3", "4", "2", 0);
        Q("11 + 1 = ?", "12", "10", "13", 0);
        Q("8 - 2 = ?", "6", "7", "5", 0);
        Q("3 + 3 + 3 = ?", "6", "9", "12", 1);
        Q("What is half of 8?", "2", "4", "6", 1);
        Q("10 x 2 = ?", "12", "20", "200", 1);
        Q("1 + 1 = ?", "2", "3", "4", 0);
        Q("4 + 3 = ?", "7", "6", "5", 0);
        Q("6 + 4 = ?", "10", "9", "12", 0);
        Q("5 + 6 = ?", "11", "9", "12", 0);
        Q("9 + 1 = ?", "10", "9", "11", 0);
        Q("8 + 8 = ?", "16", "14", "18", 0);
        Q("7 + 5 = ?", "12", "14", "13", 0);
        Q("10 + 5 = ?", "15", "14", "17", 0);
        Q("12 + 3 = ?", "15", "16", "13", 0);
        Q("25 + 25 = ?", "50", "45", "55", 0);
        Q("9 - 5 = ?", "4", "6", "3", 0);
        Q("8 - 3 = ?", "5", "3", "4", 0);
        Q("14 - 7 = ?", "7", "5", "8", 0);
        Q("20 - 10 = ?", "10", "8", "12", 0);
        Q("16 - 8 = ?", "8", "7", "9", 0);
        Q("11 - 4 = ?", "7", "5", "8", 0);
        Q("50 - 25 = ?", "25", "30", "20", 0);
        Q("13 - 6 = ?", "7", "5", "6", 0);
        Q("2 x 2 = ?", "4", "2", "6", 0);
        Q("2 x 6 = ?", "12", "10", "14", 0);
        Q("3 x 4 = ?", "12", "13", "10", 0);
        Q("4 x 4 = ?", "16", "17", "18", 0);
        Q("5 x 5 = ?", "25", "20", "30", 0);
        Q("2 x 9 = ?", "18", "16", "17", 0);
        Q("10 x 3 = ?", "30", "20", "40", 0);
        Q("5 x 4 = ?", "20", "30", "10", 0);
        Q("6 x 3 = ?", "18", "17", "19", 0);
        Q("7 x 2 = ?", "14", "13", "16", 0);
        Q("6 / 2 = ?", "3", "1", "2", 0);
        Q("12 / 3 = ?", "4", "5", "3", 0);
        Q("16 / 4 = ?", "4", "2", "5", 0);
        Q("15 / 5 = ?", "3", "1", "4", 0);
        Q("10 / 5 = ?", "2", "4", "1", 0);
        Q("8 / 2 = ?", "4", "5", "6", 0);
        Q("What number comes after 19?", "20", "18", "21", 0);
        Q("What number comes before 10?", "9", "11", "8", 0);
        Q("Which number is even?", "4", "7", "9", 0);
        Q("Which number is odd?", "7", "4", "8", 0);
        Q("How many sides does a pentagon have?", "5", "6", "4", 0);
        Q("How many sides does a hexagon have?", "6", "5", "8", 0);
        Q("How many corners does a square have?", "4", "3", "5", 0);
        Q("How many centavos are in one peso?", "100", "10", "50", 0);
        Q("Which shape has no corners?", "Circle", "Square", "Triangle", 0);
        Q("Which is the largest number?", "100", "10", "50", 0);
        Q("What is the Roman numeral for 5?", "V", "X", "I", 0);
        Q("How many zeros are in 100?", "2", "1", "3", 0);
        Q("What is 1 + 2 + 3?", "6", "5", "7", 0);
        Q("What is 2 + 2 + 2?", "6", "8", "4", 0);
        Q("How many legs do 2 dogs have?", "8", "4", "6", 0);
        Q("You have 3 apples and get 2 more. How many now?", "5", "6", "4", 0);
        Q("You have 10 candies and eat 4. How many are left?", "6", "5", "7", 0);
        Q("How many days are in 2 weeks?", "14", "7", "12", 0);
        Q("How many wheels do 2 bicycles have?", "4", "2", "6", 0);
        Q("What is a dozen?", "12", "10", "6", 0);
        Q("How many minutes are in half an hour?", "30", "15", "60", 0);
        Q("Which number is between 4 and 6?", "5", "3", "7", 0);
        Q("Which number is greater, 6 or 8?", "8", "6", "7", 0);
        Q("Count by 10s: 10, 20, 30, ?", "40", "50", "35", 0);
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
        Q("Which part is the brain of the computer?", "CPU", "Mouse", "Speaker", 0);
        Q("Which device takes photos on a phone?", "Camera", "Speaker", "Charger", 0);
        Q("What do you press to turn on a computer?", "Power button", "Mouse", "Spacebar", 0);
        Q("Which device plays sound?", "Speaker", "Monitor", "Keyboard", 0);
        Q("Which app is used to send emails?", "Gmail", "Paint", "Calculator", 0);
        Q("Which one is a search engine?", "Google", "Word", "Paint", 0);
        Q("What does the Space bar do?", "Makes a space", "Prints a page", "Turns off the PC", 0);
        Q("Which key deletes letters backward?", "Backspace", "Tab", "Enter", 0);
        Q("Which shortcut pastes?", "Ctrl+V", "Ctrl+C", "Ctrl+P", 0);
        Q("Which shortcut saves?", "Ctrl+S", "Ctrl+Q", "Ctrl+B", 0);
        Q("A small picture on the desktop is called?", "Icon", "Wire", "Cable", 0);
        Q("Which device lets you hear sound privately?", "Headphones", "Keyboard", "Scanner", 0);
        Q("YouTube is mostly for?", "Watching videos", "Printing", "Typing", 0);
        Q("A computer you can carry is a?", "Laptop", "Printer", "Monitor", 0);
        Q("Which one stores files in the cloud?", "Google Drive", "Calculator", "Paint", 0);
        Q("What does a scanner do?", "Copies paper to the computer", "Plays music", "Types words", 0);
        Q("What protects a computer from viruses?", "Antivirus", "Speaker", "Mouse", 0);
        Q("Which one is a phone brand?", "Samsung", "Windows", "Chrome", 0);
        Q("A secret word to log in is a?", "Password", "Printer", "Pixel", 0);
        Q("Which one is a video call app?", "Zoom", "Excel", "Paint", 0);
        Q("Which number system do computers use?", "Binary", "Roman", "Metric", 0);
        Q("What does Ctrl+Z do?", "Undo", "Print", "Close", 0);
        Q("The @ symbol is used in?", "Email addresses", "Math", "Music", 0);
        Q("Which one is used to draw on a computer?", "Paint", "Calculator", "Clock", 0);
        Q("Which device records your voice?", "Microphone", "Mouse", "Printer", 0);
        Q("Which device shows you on a video call?", "Webcam", "Keyboard", "Speaker", 0);
        Q("What is a flash drive used for?", "Storing files", "Cooking", "Cleaning", 0);
        Q("Which app is used to type documents?", "Microsoft Word", "Paint", "Calculator", 0);
        Q("Which app is used to make slideshows?", "PowerPoint", "Notepad", "Calculator", 0);
        Q("Which app is used for spreadsheets?", "Excel", "Paint", "Chrome", 0);
        Q("Which one is a video game console?", "PlayStation", "Keyboard", "Mouse", 0);
        Q("Which company makes the iPhone?", "Apple", "Samsung", "Google", 0);
        Q("Which company makes Windows?", "Microsoft", "Apple", "Google", 0);
        Q("What is Google Maps used for?", "Finding directions", "Typing", "Printing", 0);
        Q("Which key makes capital letters?", "Shift", "Tab", "Esc", 0);
        Q("Which key cancels or exits?", "Esc", "Enter", "Space", 0);
        Q("The X button on a window does what?", "Closes it", "Prints it", "Saves it", 0);
        Q("Which shortcut selects everything?", "Ctrl+A", "Ctrl+Z", "Ctrl+X", 0);
        Q("Which shortcut cuts?", "Ctrl+X", "Ctrl+C", "Ctrl+S", 0);
        Q("Which shortcut prints?", "Ctrl+P", "Ctrl+Q", "Ctrl+B", 0);
        Q("What does the Recycle Bin hold?", "Deleted files", "Music", "Games", 0);
        Q("Which device gives Wi-Fi at home?", "Router", "Printer", "Speaker", 0);
        Q("What is a computer virus?", "A harmful program", "A real sickness", "A game", 0);
        Q("Which password is the strongest?", "T7#kP9!x", "1234", "abc", 0);
        Q("Should you share your password?", "No", "Yes", "With everyone", 0);
        Q("What does download mean?", "Save a file from the internet", "Delete a file", "Print a file", 0);
        Q("What does upload mean?", "Send a file to the internet", "Delete a file", "Turn off", 0);
        Q("What does online mean?", "Connected to the internet", "Turned off", "Broken", 0);
        Q("What does offline mean?", "Not connected to the internet", "Very fast", "Very loud", 0);
        Q("Which one is a tablet?", "iPad", "Printer", "Mouse", 0);
        Q("Which one is a messaging app?", "Messenger", "Paint", "Excel", 0);
        Q("What is TikTok mostly used for?", "Short videos", "Typing", "Printing", 0);
        Q("What is an emoji?", "A small picture icon", "A kind of cable", "A mouse", 0);
        Q("What does a keyboard have?", "Keys", "Wheels", "Wings", 0);
        Q("Which part of a mouse scrolls pages?", "The wheel", "The cable", "The screen", 0);
        Q("What do programmers write?", "Code", "Songs", "Recipes", 0);
        Q("What is a bug in a program?", "A mistake in the code", "An insect", "A game", 0);
        Q("What is an app?", "A program on a phone or computer", "A cable", "A battery", 0);
        Q("Which one is a web address?", "www.google.com", "12345", "Ctrl+C", 0);
        Q("What is Bluetooth used for?", "Wireless connection", "Cooking", "Washing", 0);
        Q("Which device charges a phone?", "Charger", "Mouse", "Keyboard", 0);
        Q("What powers a laptop when unplugged?", "Battery", "Mouse", "Keyboard", 0);
        Q("What does Ctrl stand for?", "Control", "Computer", "Cursor", 0);
        Q("What is the Start button on Windows for?", "Opening apps and menus", "Printing", "Charging", 0);
        Q("What is a file?", "A saved document or picture", "A type of cable", "A mouse", 0);
        Q("What is a folder used for?", "Keeping files organized", "Playing music", "Printing", 0);
        Q("Pictures on a screen are made of tiny dots called?", "Pixels", "Wires", "Keys", 0);
        Q("What does Ctrl+F do?", "Finds words", "Fixes errors", "Fills the page", 0);
        Q("What does refresh do on a web page?", "Reloads the page", "Closes the browser", "Deletes the page", 0);
        Q("Which one is an email address?", "name@gmail.com", "www.google.com", "09123456789", 0);
        Q("Which camera do you use for a selfie?", "Front camera", "Speaker", "Charger", 0);
        Q("Which one is a streaming site?", "Netflix", "Paint", "Calculator", 0);
        Q("What does Mute do?", "Turns off the sound", "Makes the screen bright", "Prints a page", 0);
        Q("What does Shut down do?", "Turns off the computer", "Opens a game", "Prints a page", 0);
        Q("Which browser is made by Microsoft?", "Edge", "Excel", "Word", 0);
        Q("What does a printer need to print?", "Paper and ink", "Water", "Sand", 0);
        Q("Which one is a computer brand?", "Acer", "Pepsi", "Nike", 0);
        Q("What is a cursor?", "The arrow you move on the screen", "A kind of cable", "A battery", 0);
        Q("What does copy and paste do?", "Makes a duplicate", "Deletes a file", "Prints a file", 0);
        Q("What do we call the programs on a computer?", "Software", "Hardware", "Cable", 0);
        Q("What do we call parts you can touch, like a mouse?", "Hardware", "Software", "Internet", 0);
        Q("Which symbol is a hashtag?", "#", "@", "$", 0);
        Q("Which one is an input device?", "Keyboard", "Monitor", "Speaker", 0);
        Q("Which one is an output device?", "Monitor", "Keyboard", "Mouse", 0);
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
        Q("How many colors are there in a rainbow?", "7", "5", "9", 0);
        Q("What is the national flower of the Philippines?", "Sampaguita", "Rose", "Sunflower", 0);
        Q("Who is the president of the Philippines?", "Bongbong Marcos", "Rodrigo Duterte", "Joseph Estrada", 0);
        Q("What is the national animal of the Philippines?", "Carabao", "Tiger", "Horse", 0);
        Q("What is the national bird of the Philippines?", "Philippine Eagle", "Parrot", "Crow", 0);
        Q("What is the national language of the Philippines?", "Filipino", "English", "Spanish", 0);
        Q("How many islands does the Philippines have?", "More than 7,000", "About 100", "About 500", 0);
        Q("How many stars are on the Philippine flag?", "3", "5", "8", 0);
        Q("Which continent is the Philippines in?", "Asia", "Europe", "Africa", 0);
        Q("Which animal gives us milk?", "Cow", "Snake", "Eagle", 0);
        Q("How many hours are in a day?", "24", "12", "60", 0);
        Q("What color is a ripe tomato?", "Red", "Blue", "Black", 0);
        Q("Which one is a planet?", "Mars", "Moon", "Sun", 0);
        Q("How many letters are in the English alphabet?", "26", "24", "30", 0);
        Q("Which animal can fly?", "Bird", "Dog", "Fish", 0);
        Q("What comes after Monday?", "Tuesday", "Sunday", "Friday", 0);
        Q("Which month comes after January?", "February", "March", "December", 0);
        Q("What do plants need to grow?", "Water and sunlight", "Plastic", "Candy", 0);
        Q("Which is the largest ocean?", "Pacific", "Atlantic", "Arctic", 0);
        Q("What do we call a baby dog?", "Puppy", "Kitten", "Calf", 0);
        Q("What do we call a baby cat?", "Kitten", "Puppy", "Chick", 0);
        Q("Which animal has a very long neck?", "Giraffe", "Rabbit", "Turtle", 0);
        Q("Which one is a Filipino vehicle?", "Jeepney", "Pillow", "Spoon", 0);
        Q("What do we use to see in the dark?", "Flashlight", "Spoon", "Pillow", 0);
        Q("Which animal says woof?", "Dog", "Cat", "Cow", 0);
        Q("Which animal says moo?", "Cow", "Pig", "Duck", 0);
        Q("Which animal lays eggs?", "Chicken", "Dog", "Cat", 0);
        Q("Which animal has a trunk?", "Elephant", "Lion", "Rabbit", 0);
        Q("Which animal lives in water?", "Fish", "Dog", "Horse", 0);
        Q("Which black and white animal eats bamboo?", "Panda", "Lion", "Eagle", 0);
        Q("Which animal hops?", "Rabbit", "Snake", "Fish", 0);
        Q("Which animal is called man's best friend?", "Dog", "Cat", "Fish", 0);
        Q("Which animal has black and white stripes?", "Zebra", "Elephant", "Dog", 0);
        Q("Mixing blue and yellow makes which color?", "Green", "Purple", "Orange", 0);
        Q("Mixing red and white makes which color?", "Pink", "Green", "Black", 0);
        Q("What does a red traffic light mean?", "Stop", "Go", "Dance", 0);
        Q("What does a green traffic light mean?", "Go", "Stop", "Sleep", 0);
        Q("How many wheels does a bicycle have?", "2", "4", "6", 0);
        Q("How many wheels does a tricycle have?", "3", "2", "5", 0);
        Q("How many eyes do we have?", "2", "1", "3", 0);
        Q("How many fingers are on two hands?", "10", "8", "12", 0);
        Q("How many legs does a spider have?", "8", "6", "4", 0);
        Q("How many days does February have in a normal year?", "28", "30", "31", 0);
        Q("Which colors are in the Philippine flag?", "Blue, red, white and yellow", "Green and purple", "Black and orange", 0);
        Q("In which country is the Eiffel Tower?", "France", "Italy", "Spain", 0);
        Q("Which country has the Great Wall?", "China", "Japan", "Brazil", 0);
        Q("Which country has kangaroos?", "Australia", "Philippines", "Canada", 0);
        Q("Which country is the home of pizza?", "Italy", "Japan", "Peru", 0);
        Q("Which country is the home of sushi?", "Japan", "Spain", "Kenya", 0);
        Q("What is the highest mountain in the Philippines?", "Mount Apo", "Mayon Volcano", "Taal Volcano", 0);
        Q("Which volcano has a perfect cone shape?", "Mayon Volcano", "Mount Apo", "Taal Volcano", 0);
        Q("Which city is called the City of Golden Friendship?", "Cagayan de Oro", "Manila", "Baguio", 0);
        Q("Which city is the Summer Capital of the Philippines?", "Baguio", "Davao", "Cebu", 0);
        Q("Which city is called the Queen City of the South?", "Cebu", "Manila", "Zamboanga", 0);
        Q("Which fruit is called the king of fruits?", "Durian", "Banana", "Apple", 0);
        Q("Which festival is held in Cebu every January?", "Sinulog", "Kadayawan", "Panagbenga", 0);
        Q("Which festival is held in Davao?", "Kadayawan", "Sinulog", "Pahiyas", 0);
        Q("What is the Philippine national anthem called?", "Lupang Hinirang", "Bahay Kubo", "Jingle Bells", 0);
        Q("Which one is a Filipino folk song?", "Bahay Kubo", "Happy Birthday", "Jingle Bells", 0);
        Q("What is the Filipino word for thank you?", "Salamat", "Kumusta", "Paalam", 0);
        Q("What is the Filipino word for good morning?", "Magandang umaga", "Magandang gabi", "Paalam", 0);
        Q("What does Mabuhay mean?", "Long live or welcome", "Goodbye", "Sorry", 0);
        Q("What do we call a Filipino hut made of bamboo?", "Bahay kubo", "Igloo", "Castle", 0);
        Q("Which Filipino dish has chicken or pork in soy sauce and vinegar?", "Adobo", "Sushi", "Pizza", 0);
        Q("Which Filipino dessert has shaved ice?", "Halo-halo", "Pancit", "Adobo", 0);
        Q("Which Filipino sour soup is popular?", "Sinigang", "Ramen", "Pho", 0);
        Q("What is the national sport of the Philippines?", "Arnis", "Judo", "Karate", 0);
        Q("How many days are in a year?", "365", "360", "400", 0);
        Q("Who teaches students in school?", "Teacher", "Doctor", "Farmer", 0);
        Q("Who helps sick people get better?", "Doctor", "Farmer", "Driver", 0);
        Q("Who puts out fires?", "Firefighter", "Teacher", "Cook", 0);
        Q("Who grows rice?", "Farmer", "Singer", "Pilot", 0);
        Q("Who flies an airplane?", "Pilot", "Cook", "Teacher", 0);
        Q("What do we use to tell time?", "Clock", "Spoon", "Pillow", 0);
        Q("What do we use to write on paper?", "Pen", "Spoon", "Plate", 0);
        Q("What do we wear on our feet?", "Shoes", "Hat", "Gloves", 0);
        Q("What do we call water falling from the sky?", "Rain", "Sand", "Dust", 0);
        Q("What do we call a big storm in the Philippines?", "Typhoon", "Blizzard", "Sandstorm", 0);
        Q("Which month is Christmas in?", "December", "July", "March", 0);
        Q("What do we celebrate on December 25?", "Christmas", "Halloween", "Valentine's Day", 0);
        Q("What is the date of Philippine Independence Day?", "June 12", "July 4", "December 25", 0);
        Q("Which planet is closest to the Sun?", "Mercury", "Earth", "Saturn", 0);
        Q("Which body part do we use to see?", "Eyes", "Ears", "Nose", 0);
        Q("What do fish use to breathe?", "Gills", "Lungs", "Wings", 0);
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

    // The memory of asked questions is saved per category, so a new game
    // keeps going with questions the player has not seen yet
    string SeenKey { get { return "Seen_" + GameSettings.Category + "_" + questions.Count; } }

    void LoadSeen()
    {
        seen.Clear();
        string saved = PlayerPrefs.GetString(SeenKey, "");
        if (saved.Length == 0) return;

        foreach (string part in saved.Split(','))
        {
            int v;
            if (int.TryParse(part, out v) && v >= 0 && v < questions.Count) seen.Add(v);
        }
    }

    void SaveSeen()
    {
        PlayerPrefs.SetString(SeenKey, string.Join(",", seen));
        PlayerPrefs.Save();
    }

    // Every question is asked once before any question comes back
    int NextQuestionIndex()
    {
        if (deck.Count == 0)
        {
            for (int i = 0; i < questions.Count; i++)
                if (!seen.Contains(i)) deck.Add(i);

            // Every question has been asked, so start a new round
            if (deck.Count == 0)
            {
                seen.Clear();
                for (int i = 0; i < questions.Count; i++) deck.Add(i);
            }

            for (int i = deck.Count - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                int tmp = deck[i];
                deck[i] = deck[j];
                deck[j] = tmp;
            }

            // The next question is taken from the end, so make sure it isn't the one just asked
            int last = deck.Count - 1;
            if (deck.Count > 1 && deck[last] == lastQuestion)
            {
                int tmp = deck[last];
                deck[last] = deck[0];
                deck[0] = tmp;
            }
        }

        int pick = deck[deck.Count - 1];
        deck.RemoveAt(deck.Count - 1);
        seen.Add(pick);
        SaveSeen();
        return pick;
    }

    void SpawnQuestion()
    {
        // Pick the next question from a shuffled deck, so none repeats until all have been asked
        int index = NextQuestionIndex();
        lastQuestion = index;

        Question q = questions[index];
        correctText = q.choices[q.correctIndex];
        questionText.text = q.text;
        if (questionNumberText != null) questionNumberText.text = GameSettings.CategoryName + " (" + GameSettings.DifficultyName + ") - Question " + (questionsAnswered + 1);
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
                Play(shieldSound);
                ShowFeedback("SHIELD!", c);
                break;

            case PowerUpType.Fifty:
                Play(fiftySound);
                if (CrossOutOneWrongGate()) ShowFeedback("50/50!", c);
                else ShowFeedback("50/50 (nothing to remove)", c);
                break;

            case PowerUpType.Slow:
                slowTimer = slowDuration;
                player.speedMultiplier = slowMultiplier;
                Play(slowSound);
                ShowFeedback("SLOW!", c);
                break;

            case PowerUpType.Double:
                doubleLeft = doubleCount;
                Play(doubleSound);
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
            // A wrong answer costs one life
            lives--;
            UpdateLivesUI();

            if (lives > 0)
            {
                string answer = correctText;   // remember it before the next question replaces it
                Play(wrongSound);
                ShowFeedback("Wrong! Answer: " + answer, new Color(1f, 0.4f, 0.4f));
                StartCoroutine(Flash(new Color(1f, 0.2f, 0.2f), 0.3f));
                Destroy(currentRow);
                SpawnQuestion();
            }
            else
            {
                GameOver();
            }
        }
    }

    void UpdateLivesUI()
    {
        if (livesText == null) return;
        livesText.text = "Lives: " + lives;
        livesText.color = (lives <= 1) ? new Color(1f, 0.35f, 0.35f) : Color.white;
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