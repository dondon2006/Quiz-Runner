using UnityEngine;

// Remembers the player's choices when the scene changes. No need to put this on an object.
public static class GameSettings
{
    public static readonly string[] CategoryNames = { "Math", "IT", "General Knowledge" };

    // 0 = Math, 1 = IT, 2 = General Knowledge
    public static int Category = 0;

    const string CharacterKey = "Character";

    // 0 = male, 1 = female (saved, so the menu remembers it next time)
    public static int Character
    {
        get { return PlayerPrefs.GetInt(CharacterKey, 0); }
        set { PlayerPrefs.SetInt(CharacterKey, value); PlayerPrefs.Save(); }
    }

    public static string CategoryName
    {
        get { return CategoryNames[Mathf.Clamp(Category, 0, CategoryNames.Length - 1)]; }
    }

    // Each category keeps its own best score
    public static string HighScoreKey
    {
        get { return "HighScore_" + Category; }
    }
}