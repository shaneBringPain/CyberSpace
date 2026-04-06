using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;

/// <summary>
/// Options panel — scalable, add settings here as the game grows.
/// Currently supports: master/music/SFX volume, fullscreen toggle.
/// </summary>
public class OptionsController : MonoBehaviour
{
    [Header("Audio")]
    [SerializeField] private AudioMixer audioMixer;
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;

    [Header("Display")]
    [SerializeField] private Toggle fullscreenToggle;

    [Header("Terminal Theme (future)")]
    // Colour themes for terminal — add Dropdown here when ready
    // [SerializeField] private TMPro.TMP_Dropdown terminalThemeDropdown;

    [Header("Back")]
    [SerializeField] private MainMenuController mainMenu;  // null if standalone scene

    private const string MasterVol = "MasterVolume";
    private const string MusicVol  = "MusicVolume";
    private const string SFXVol    = "SFXVolume";

    void Start()
    {
        // Load saved prefs
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.value = PlayerPrefs.GetFloat(MasterVol, 0.75f);
            masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
        }
        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.value = PlayerPrefs.GetFloat(MusicVol, 0.7f);
            musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        }
        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.value = PlayerPrefs.GetFloat(SFXVol, 0.8f);
            sfxVolumeSlider.onValueChanged.AddListener(SetSFXVolume);
        }
        if (fullscreenToggle != null)
        {
            fullscreenToggle.isOn = Screen.fullScreen;
            fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
        }
    }

    public void SetMasterVolume(float value)
    {
        audioMixer?.SetFloat(MasterVol, Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f);
        PlayerPrefs.SetFloat(MasterVol, value);
    }

    public void SetMusicVolume(float value)
    {
        audioMixer?.SetFloat(MusicVol, Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f);
        PlayerPrefs.SetFloat(MusicVol, value);
    }

    public void SetSFXVolume(float value)
    {
        audioMixer?.SetFloat(SFXVol, Mathf.Log10(Mathf.Max(value, 0.0001f)) * 20f);
        PlayerPrefs.SetFloat(SFXVol, value);
    }

    public void SetFullscreen(bool value)
    {
        Screen.fullScreen = value;
    }

    public void OnBackClicked()
    {
        PlayerPrefs.Save();
        if (mainMenu != null)
            mainMenu.ShowMain();
        else
            UnityEngine.SceneManagement.SceneManager.LoadScene("MainMenu");
    }
}
