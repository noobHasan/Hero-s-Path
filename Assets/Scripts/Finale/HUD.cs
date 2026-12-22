using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

// Hearts, stamina bar, treasure arrow and messages
public class HUD : MonoBehaviour
{
    public static HUD instance;
    public Image[] hearts;
    public Image staminaFill;
    public RectTransform arrow;
    public TextMeshProUGUI distanceText;
    public TextMeshProUGUI messageText;
    public TextMeshProUGUI levelText;
    public TextMeshProUGUI scoreText;
    public Image hitFlash;

    void Awake()
    {
        instance = this;
    }

    void Start()
    {
        levelText.text = LevelManager.instance.Level.levelName;
        messageText.alpha = 0f;
        hitFlash.color = Color.clear;
        Message(LevelManager.instance.Level.levelName.ToUpper());
    }

    void Update()
    {
        PlayerController player = PlayerController.instance;
        staminaFill.fillAmount = player.stamina / player.maxStamina;
        for (int i = 0; i < hearts.Length; i++)
            hearts[i].color = i < PlayerHealth.instance.health ? Color.white : new Color(0f, 0f, 0f, 0.35f);

        // Day 27 : the arrow always points to the nearest treasure
        Treasure target = TreasureManager.instance.Nearest(player.transform.position);
        arrow.parent.gameObject.SetActive(target);
        if (!target) return;
        Vector3 toTarget = target.transform.position - player.transform.position;
        Vector3 local = Camera.main.transform.InverseTransformDirection(toTarget);
        float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
        arrow.localRotation = Quaternion.Euler(0f, 0f, -angle);
        distanceText.text = Mathf.RoundToInt(toTarget.magnitude) + " m";
    }

    void OnDestroy()
    {
        messageText.DOKill();
        messageText.transform.DOKill();
        hitFlash.DOKill();
    }

    public static void Message(string text)
    {
        if (!instance) return;
        TextMeshProUGUI m = instance.messageText;
        m.DOKill();
        m.transform.DOKill();
        m.text = text;
        m.alpha = 1f;
        m.transform.localScale = Vector3.one * 0.4f;
        m.transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack);
        m.DOFade(0f, 0.5f).SetDelay(1.6f);
    }

    public void HitFlash()
    {
        hitFlash.color = new Color(1f, 0f, 0f, 0.45f);
        hitFlash.DOFade(0f, 0.5f).SetUpdate(true);
        CameraShake.Shake(0.35f, 0.35f);
    }

    public void ShowScore(int score)
    {
        scoreText.text = "Score " + score + "   |   Best " + LevelManager.BestScore;
    }
}
