using UnityEngine;
using DG.Tweening;

public class Treasure : MonoBehaviour
{
    public Transform model;
    public ParticleSystem collectEffect;
    public float spinSpeed = 90f;

    private bool isCollected;           // Day 18: stops one treasure from being counted twice

    private void Update()
    {
        if (isCollected || !model) return;
        model.Rotate(0f, spinSpeed * Time.deltaTime, 0f, Space.World);
        model.localPosition = Vector3.up * (0.6f + Mathf.Sin(Time.time * 2.5f) * 0.15f);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (isCollected || !other.CompareTag("Player")) return;
        isCollected = true;

        TreasureManager.instance.CollectTreasure(this);
        if (AudioManager.instance) AudioManager.instance.Play("collect");
        if (collectEffect)
        {
            collectEffect.transform.SetParent(null);
            collectEffect.Play();
            Destroy(collectEffect.gameObject, 2f);
        }

        transform.DOScale(Vector3.zero, 0.35f).SetEase(Ease.InBack).SetUpdate(true)
            .OnComplete(() => Destroy(gameObject));
    }
}
