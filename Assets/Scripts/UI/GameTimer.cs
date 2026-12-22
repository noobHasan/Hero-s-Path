using UnityEngine;
using TMPro;

public class GameTimer : MonoBehaviour
{
    public TextMeshProUGUI timerText;
    public float startTime = 60f;

    public static GameTimer instance;
    public float currentTime;
    private int lastSecond;
    private bool timerStarted;


    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        currentTime = startTime;
        UpdateTimerUI();
    }

    // Update is called once per frame
    void Update()
    {
        if(!timerStarted && IsPlayerInput())
        {
            timerStarted = true;
        }

        if (timerStarted)
        {
            currentTime -= Time.deltaTime;
            currentTime = Mathf.Clamp(currentTime,0f,startTime);

            UpdateTimerUI();

            if(currentTime <= 0)
            {
                TimerEnded();
            }
        }
    }

    public void UpdateTimerUI()
    {
        int second = Mathf.CeilToInt(currentTime);
        timerText.text = "Time: " + second;
        timerText.color = second <= 10 ? Color.red : Color.white;
        if (timerStarted && second <= 5 && second > 0 && second != lastSecond && AudioManager.instance)
            AudioManager.instance.Play("tick");
        lastSecond = second;
    }

    // Day 22 : the clock power-up calls this
    public void AddTime(float seconds)
    {
        currentTime += seconds;
        startTime = Mathf.Max(startTime, currentTime);
        UpdateTimerUI();
    }

    bool IsPlayerInput()
    {
        return PlayerController.botMove.HasValue || Input.GetAxisRaw("Horizontal") != 0 || Input.GetAxisRaw("Vertical") != 0 || Input.GetButtonDown("Jump");
    }

    public void TimerEnded()
    {
        timerStarted = false;
        Debug.Log("Time Up!");
        GameManager.instance.GameOver();
    }
}
