
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;
using UnityEngine.Events;

public class MainMenuController : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string newGameScene = "Outside";

    [Header("Buttons")]
    [SerializeField] private Button continueButton;

    [Header("Panels")]
    [SerializeField] private GameObject settingsPanel;

    [Header("Volume Sliders")]
    [SerializeField] private Slider masterSlider;
    [SerializeField] private Slider musicSlider;
    [SerializeField] private Slider sfxSlider;

    [Header("Audio Mixer")]
    [SerializeField] private AudioMixer audioMixer;

    [Header("Continue Event")]
    public UnityEvent onContinueRequested;

    private const string MASTER_KEY = "MasterVolume";
    private const string MUSIC_KEY = "MusicVolume";
    private const string SFX_KEY = "SFXVolume";

    private void Start()
    {
        // Settings tidak langsung terbuka.
        if (settingsPanel != null)
            settingsPanel.SetActive(false);

        // Continue menunggu pemeriksaan data save.
        SetContinueAvailable(false);

        SetupSliders();
        LoadVolumeSettings();
    }

    private void SetupSliders()
    {
        if (masterSlider != null)
            masterSlider.onValueChanged.AddListener(SetMasterVolume);

        if (musicSlider != null)
            musicSlider.onValueChanged.AddListener(SetMusicVolume);

        if (sfxSlider != null)
            sfxSlider.onValueChanged.AddListener(SetSFXVolume);
    }

    public void NewGame()
    {
        Debug.Log("Memulai New Game...");

        SceneManager.LoadScene(newGameScene);
    }

    public void ContinueGame()
    {
        if (continueButton != null &&
            !continueButton.interactable)
            return;

        Debug.Log("Continue dipilih.");

        onContinueRequested?.Invoke();
    }

    public void OpenSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(true);
    }

    public void CloseSettings()
    {
        if (settingsPanel != null)
            settingsPanel.SetActive(false);
    }

    public void ExitGame()
    {
        Debug.Log("Keluar dari game.");

        Application.Quit();
    }

    public void SetContinueAvailable(bool available)
    {
        if (continueButton != null)
            continueButton.interactable = available;
    }

    private void LoadVolumeSettings()
    {
        float master = PlayerPrefs.GetFloat(MASTER_KEY, 0.8f);
        float music = PlayerPrefs.GetFloat(MUSIC_KEY, 0.7f);
        float sfx = PlayerPrefs.GetFloat(SFX_KEY, 0.9f);

        if (masterSlider != null)
            masterSlider.SetValueWithoutNotify(master);

        if (musicSlider != null)
            musicSlider.SetValueWithoutNotify(music);

        if (sfxSlider != null)
            sfxSlider.SetValueWithoutNotify(sfx);

        ApplyMixerVolume("MasterVolume", master);
        ApplyMixerVolume("MusicVolume", music);
        ApplyMixerVolume("SFXVolume", sfx);
    }

    public void SetMasterVolume(float value)
    {
        PlayerPrefs.SetFloat(MASTER_KEY, value);

        if (audioMixer == null)
            AudioListener.volume = value;
        else
            ApplyMixerVolume("MasterVolume", value);

        PlayerPrefs.Save();
    }

    public void SetMusicVolume(float value)
    {
        PlayerPrefs.SetFloat(MUSIC_KEY, value);

        ApplyMixerVolume("MusicVolume", value);

        PlayerPrefs.Save();
    }

    public void SetSFXVolume(float value)
    {
        PlayerPrefs.SetFloat(SFX_KEY, value);

        ApplyMixerVolume("SFXVolume", value);

        PlayerPrefs.Save();
    }

    private void ApplyMixerVolume(string parameter, float value)
    {
        if (audioMixer == null)
            return;

        float decibels = value <= 0.0001f
            ? -80f
            : Mathf.Log10(value) * 20f;

        bool success = audioMixer.SetFloat(
            parameter,
            decibels
        );

        if (!success)
        {
            Debug.LogWarning(
                "Parameter Audio Mixer tidak ditemukan: " +
                parameter
            );
        }
    }
}
