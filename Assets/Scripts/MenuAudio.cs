using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Put on an empty object called "MenuAudio" in the MainMenu scene (with one AudioSource for the music).
public class MenuAudio : MonoBehaviour
{
    [Header("Music")]
    public AudioSource musicSource;
    [Range(0f, 1f)] public float musicVolume = 0.5f;
    public float fadeInTime = 2f;

    [Header("Button click sound (optional)")]
    public AudioClip clickSound;
    [Range(0f, 1f)] public float clickVolume = 0.8f;

    [Header("Mute button label (optional)")]
    public TMP_Text muteLabel;

    AudioSource sfxSource;

    void Start()
    {
        // A second source for button clicks, made automatically
        sfxSource = gameObject.AddComponent<AudioSource>();
        sfxSource.playOnAwake = false;

        if (musicSource != null)
        {
            musicSource.loop = true;
            musicSource.mute = GameSettings.MusicMuted;
            musicSource.volume = 0f;
            if (!musicSource.isPlaying) musicSource.Play();
            StartCoroutine(FadeIn());
        }

        // Every button in the menu plays the click sound
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include))
            b.onClick.AddListener(PlayClick);

        UpdateLabel();
    }

    IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < fadeInTime)
        {
            t += Time.unscaledDeltaTime;
            musicSource.volume = Mathf.Lerp(0f, musicVolume, t / fadeInTime);
            yield return null;
        }
        musicSource.volume = musicVolume;
    }

    // Hook this to the Music button's On Click
    public void ToggleMusic()
    {
        GameSettings.MusicMuted = !GameSettings.MusicMuted;
        if (musicSource != null) musicSource.mute = GameSettings.MusicMuted;
        UpdateLabel();
    }

    public void PlayClick()
    {
        if (clickSound != null && sfxSource != null)
            sfxSource.PlayOneShot(clickSound, clickVolume);
    }

    void UpdateLabel()
    {
        if (muteLabel != null)
            muteLabel.text = GameSettings.MusicMuted ? "Music: OFF" : "Music: ON";
    }
}