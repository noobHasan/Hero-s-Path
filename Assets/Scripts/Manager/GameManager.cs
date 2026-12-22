using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    public static GameManager instance;
    public PauseManager pauseManager;
    public GameObject winPanel;
    public GameObject gameOverPanel;

    public bool isGameOver;

    private void Awake()
    {
        instance = this;
        Time.timeScale = 1f;            // Day 18: a new scene always starts un-paused
    }

    void Update()
    {
        if (isGameOver) return;
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (pauseManager.isPaused) pauseManager.ResumeGame();
            else pauseManager.PauseGame();
        }
    }

    public void WinGame()
    {
        if (isGameOver) return;

        isGameOver = true;
        if (LevelManager.instance) LevelManager.instance.LevelWon();
        if (AudioManager.instance) AudioManager.instance.Play("win");
        winPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void GameOver()
    {
        if (isGameOver) return;

        isGameOver = true;
        if (AudioManager.instance) AudioManager.instance.Play("lose");
        gameOverPanel.SetActive(true);
        Time.timeScale = 0f;
    }

    public void RestartGame()
    {
        Time.timeScale = 1f;            // Day 18: without this line the restarted game stays frozen
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadNextScene()
    {
        Time.timeScale = 1f;
        LevelManager.NextLevel();       // Day 26: next level instead of a scene that does not exist
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void LoadMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(0);
    }
}
