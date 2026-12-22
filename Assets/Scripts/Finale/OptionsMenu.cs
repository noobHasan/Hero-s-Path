using UnityEngine;
using UnityEngine.UI;

// Day 28 : volume settings that are remembered after the game is closed
public class OptionsMenu : MonoBehaviour
{
    public Slider musicSlider;
    public Slider sfxSlider;

    void Start()
    {
        musicSlider.value = PlayerPrefs.GetFloat("music", 0.5f);
        sfxSlider.value = PlayerPrefs.GetFloat("sfx", 0.8f);
        musicSlider.onValueChanged.AddListener(v => Save("music", v));
        sfxSlider.onValueChanged.AddListener(v => Save("sfx", v));
    }

    void Save(string key, float value)
    {
        PlayerPrefs.SetFloat(key, value);
        if (AudioManager.instance) AudioManager.instance.ApplyVolume();
    }
}
