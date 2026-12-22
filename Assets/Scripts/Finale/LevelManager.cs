using UnityEngine;

[System.Serializable]
public class LevelData
{
    public string levelName;
    public int treasures;
    public float time;
    public int guards;
    public bool traffic;
    public bool night;
}

// Day 26 : one scene, many levels. Only the numbers change.
[DefaultExecutionOrder(-50)]
public class LevelManager : MonoBehaviour
{
    public static LevelManager instance;
    public static int current;

    public LevelData[] levels;
    public GuardAI[] guards;
    public GameObject trafficRoot;
    public GameObject nightRoot;
    public Light sun;
    public Material daySky;
    public Material nightSky;

    public LevelData Level => levels[current];
    public int score;

    public static int Unlocked => PlayerPrefs.GetInt("level", 1);
    public static int BestScore => PlayerPrefs.GetInt("best", 0);

    void Awake()
    {
        instance = this;
        current = Mathf.Clamp(current, 0, levels.Length - 1);

        FindFirstObjectByType<TreasureManager>().totalTreasure = Level.treasures;
        FindFirstObjectByType<GameTimer>().startTime = Level.time;
        for (int i = 0; i < guards.Length; i++) guards[i].gameObject.SetActive(i < Level.guards);
        trafficRoot.SetActive(Level.traffic);
        SetNight(Level.night);
    }

    void SetNight(bool night)
    {
        nightRoot.SetActive(night);
        sun.intensity = night ? 0.6f : 1.6f;
        sun.color = night ? new Color(0.55f, 0.65f, 1f) : new Color(1f, 0.95f, 0.85f);
        RenderSettings.skybox = night ? nightSky : daySky;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = night ? new Color(0.24f, 0.3f, 0.52f) : new Color(0.55f, 0.68f, 0.85f);
        RenderSettings.ambientEquatorColor = night ? new Color(0.22f, 0.23f, 0.4f) : new Color(0.55f, 0.58f, 0.6f);
        RenderSettings.ambientGroundColor = night ? new Color(0.06f, 0.06f, 0.1f) : new Color(0.35f, 0.34f, 0.32f);
    }

    public void LevelWon()
    {
        score = Mathf.CeilToInt(GameTimer.instance.currentTime) * 10 + PlayerHealth.instance.health * 100;
        if (score > BestScore) PlayerPrefs.SetInt("best", score);
        PlayerPrefs.SetInt("level", Mathf.Clamp(current + 2, Unlocked, levels.Length));
        PlayerPrefs.Save();
        HUD.instance.ShowScore(score);
    }

    public static void NextLevel()
    {
        current++;
        if (instance && current >= instance.levels.Length) current = 0;
    }
}
