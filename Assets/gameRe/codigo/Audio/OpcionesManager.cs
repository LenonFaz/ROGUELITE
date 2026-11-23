using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.UI;
using TMPro;

public class OptionsMenu : MonoBehaviour
{
    [Header("Audio")]
    public AudioMixer audioMixer;
    public Slider volumeSlider;

    [Header("Brillo")]
    public Slider brightnessSlider;
    public Image brightnessOverlay;

    [Header("Gráficos")]
    public TMP_Dropdown resolutionDropdown;
    public TMP_Dropdown qualityDropdown;
    public Toggle fullscreenToggle;

    private List<Vector2Int> resolutions = new List<Vector2Int>();

    void Start()
    {
        SetupResolutions();
        SetupQuality();
        LoadSettings();
        volumeSlider.onValueChanged.AddListener(SetVolume);
        brightnessSlider.onValueChanged.AddListener(SetBrightness);
        resolutionDropdown.onValueChanged.AddListener(SetResolution);
        qualityDropdown.onValueChanged.AddListener(SetQuality);
        fullscreenToggle.onValueChanged.AddListener(SetFullscreen);
    }

    void SetupResolutions()
    {
        resolutionDropdown.ClearOptions();
        var options = new List<string>();

        foreach (Resolution r in Screen.resolutions)
        {
            var size = new Vector2Int(r.width, r.height);
            if (!resolutions.Contains(size))
            {
                resolutions.Add(size);
                options.Add(r.width + " x " + r.height);
            }
        }
        resolutionDropdown.AddOptions(options);
    }

    void SetupQuality()
    {
        qualityDropdown.ClearOptions();
        qualityDropdown.AddOptions(new List<string>(QualitySettings.names));
    }

    public void SetVolume(float value)
    {
        audioMixer.SetFloat("MasterVolume", Mathf.Log10(value) * 20f);
        PlayerPrefs.SetFloat("Volume", value);
    }

    public void SetBrightness(float value)
    {
        Color c = brightnessOverlay.color;
        c.a = 1f - value;
        brightnessOverlay.color = c;
        PlayerPrefs.SetFloat("Brightness", value);
    }

    public void SetResolution(int index)
    {
        Vector2Int r = resolutions[index];
        Screen.SetResolution(r.x, r.y, Screen.fullScreen);
        PlayerPrefs.SetInt("ResolutionIndex", index);
    }

    public void SetQuality(int index)
    {
        QualitySettings.SetQualityLevel(index);
        PlayerPrefs.SetInt("Quality", index);
    }

    public void SetFullscreen(bool isFullscreen)
    {
        Screen.fullScreen = isFullscreen;
        PlayerPrefs.SetInt("Fullscreen", isFullscreen ? 1 : 0);
    }

    void LoadSettings()
    {
        float volume = PlayerPrefs.GetFloat("Volume", 0.75f);
        float brightness = PlayerPrefs.GetFloat("Brightness", 1f);
        int quality = PlayerPrefs.GetInt("Quality", QualitySettings.GetQualityLevel());
        bool fullscreen = PlayerPrefs.GetInt("Fullscreen", Screen.fullScreen ? 1 : 0) == 1;

        int defaultRes = resolutions.IndexOf(new Vector2Int(Screen.width, Screen.height));
        if (defaultRes < 0) defaultRes = resolutions.Count - 1;
        int resIndex = Mathf.Clamp(PlayerPrefs.GetInt("ResolutionIndex", defaultRes), 0, resolutions.Count - 1);

        volumeSlider.SetValueWithoutNotify(volume);
        brightnessSlider.SetValueWithoutNotify(brightness);
        qualityDropdown.SetValueWithoutNotify(quality);
        resolutionDropdown.SetValueWithoutNotify(resIndex);
        fullscreenToggle.SetIsOnWithoutNotify(fullscreen);

        SetVolume(volume);
        SetBrightness(brightness);
        SetQuality(quality);
        SetResolution(resIndex);
        SetFullscreen(fullscreen);
    }

    void OnDisable()
    {
        PlayerPrefs.Save();
    }
}