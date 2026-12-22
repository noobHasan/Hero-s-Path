using UnityEngine;

// Day 25 : three hearts
public class PlayerHealth : MonoBehaviour
{
    public static PlayerHealth instance;
    public int maxHealth = 3;
    public int health;
    public float safeTime = 1.5f;       // short protection after every hit

    private float safeUntil;
    private Renderer[] renderers;

    void Awake()
    {
        instance = this;
        health = maxHealth;
        renderers = GetComponentsInChildren<Renderer>();
    }

    void Update()
    {
        bool blink = Time.time < safeUntil && Mathf.Repeat(Time.time, 0.2f) < 0.1f;
        foreach (Renderer r in renderers) r.enabled = !blink;
    }

    public void TakeDamage(Vector3 direction, float force)
    {
        if (Time.time < safeUntil || GameManager.instance.isGameOver) return;
        safeUntil = Time.time + safeTime;
        health--;
        PlayerController.instance.Knockback(direction, force);
        if (AudioManager.instance) AudioManager.instance.Play("hit");
        HUD.instance.HitFlash();
        if (health <= 0) GameManager.instance.GameOver();
    }
}
