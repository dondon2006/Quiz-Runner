using UnityEngine;

// Put on the Player in your game scene.
// It shows the character picked in the menu and hides the other one.
public class CharacterSelector : MonoBehaviour
{
    public PlayerController player;
    public GameObject[] characters;   // 0 = male, 1 = female

    void Awake()
    {
        int pick = Mathf.Clamp(GameSettings.Character, 0, characters.Length - 1);

        for (int i = 0; i < characters.Length; i++)
            if (characters[i] != null) characters[i].SetActive(i == pick);

        // Give the jump animation to the character that is showing
        if (player != null && characters[pick] != null)
        {
            Animator a = characters[pick].GetComponentInChildren<Animator>(true);
            if (a != null) player.animator = a;
        }
    }
}