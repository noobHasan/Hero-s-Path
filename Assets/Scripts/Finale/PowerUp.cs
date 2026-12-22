using System.Collections;
using UnityEngine;

// Day 22 : one script, three power-ups
public class PowerUp : MonoBehaviour
{
    public enum Type { Speed, Time, Magnet }
    public Type type;
    public float duration = 6f;

    private bool used;

    void Update()
    {
        transform.Rotate(0f, 120f * Time.deltaTime, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (used || !other.CompareTag("Player")) return;
        used = true;
        if (AudioManager.instance) AudioManager.instance.Play("power");
        PlayerController player = other.GetComponentInParent<PlayerController>();
        player.StartCoroutine(Apply(player, type, duration));
        Destroy(gameObject);
    }

    static IEnumerator Apply(PlayerController player, Type type, float duration)
    {
        if (type == Type.Time)
        {
            GameTimer.instance.AddTime(10f);
            HUD.Message("+10 SECONDS");
        }
        else if (type == Type.Speed)
        {
            HUD.Message("SPEED BOOST");
            player.speedBoost = 1.6f;
            yield return new WaitForSeconds(duration);
            player.speedBoost = 1f;
        }
        else
        {
            HUD.Message("MAGNET");
            for (float t = 0; t < duration; t += Time.deltaTime)
            {
                foreach (Treasure treasure in TreasureManager.instance.activeTreasures.ToArray())
                {
                    Vector3 target = player.transform.position + Vector3.up * 0.5f;
                    if (Vector3.Distance(treasure.transform.position, target) < 12f)
                        treasure.transform.position = Vector3.MoveTowards(treasure.transform.position, target, 14f * Time.deltaTime);
                }
                yield return null;
            }
        }
    }
}
