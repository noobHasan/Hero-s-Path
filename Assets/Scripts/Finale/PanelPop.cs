using UnityEngine;
using DG.Tweening;

// Day 29 : a panel pops in instead of just appearing
public class PanelPop : MonoBehaviour
{
    void OnEnable()
    {
        transform.localScale = Vector3.one * 0.7f;
        transform.DOScale(1f, 0.35f).SetEase(Ease.OutBack).SetUpdate(true);
    }
}
