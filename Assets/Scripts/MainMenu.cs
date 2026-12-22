using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;

public class MainMenu : MonoBehaviour
{
    public GameObject optionPanel;
    public TextMeshProUGUI bestText;

    void Start()
    {
        Time.timeScale = 1f;
        if (optionPanel) optionPanel.SetActive(false);
        if (bestText) bestText.text = "Level " + LevelManager.Unlocked + "   |   Best score " + LevelManager.BestScore;
    }

    public void PlayGame()
    {
        LevelManager.current = LevelManager.Unlocked - 1;
        SceneManager.LoadScene("Gameplay");
    }

    public void QuitGame()
    {
        Application.Quit();
    }

    // Day 28 : these two were left empty on Day 11
    public void OptionButtonPressed()
    {
        optionPanel.SetActive(true);
    }

    public void CloseOptionPanel()
    {
        optionPanel.SetActive(false);
    }
}
