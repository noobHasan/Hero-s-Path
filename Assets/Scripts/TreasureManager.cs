using UnityEngine;
using System.Collections.Generic;

public class TreasureManager : MonoBehaviour
{
    public static TreasureManager instance;
    public TreasureUI treasureUI;

    public GameObject treasurePrefab;
    public List<Transform> spawnPoints = new List<Transform>();
    public int totalTreasure;
    public int collectedTreasures;

    public readonly List<Treasure> activeTreasures = new List<Treasure>();

    private void Awake()
    {
        instance = this;
    }

    private void Start()
    {
        SpawnTreasures();
    }

    public void CollectTreasure(Treasure treasure)
    {
        activeTreasures.Remove(treasure);
        collectedTreasures++;
        treasureUI.UpdateTreasureText(collectedTreasures, totalTreasure);
    }

    void SpawnTreasures()
    {
        List<Transform> availablePoints = new List<Transform>(spawnPoints);
        // Day 18: never ask for more treasures than there are spawn points
        totalTreasure = Mathf.Min(totalTreasure, availablePoints.Count);

        for (int i = 0; i < totalTreasure; i++)
        {
            int randomIndex = Random.Range(0, availablePoints.Count);
            Transform spawnPoint = availablePoints[randomIndex];
            GameObject obj = Instantiate(treasurePrefab, spawnPoint.position + Vector3.up * 0.5f, Quaternion.identity);
            activeTreasures.Add(obj.GetComponent<Treasure>());
            availablePoints.RemoveAt(randomIndex);
        }
    }

    public Treasure Nearest(Vector3 from)
    {
        Treasure best = null;
        float bestDistance = float.MaxValue;
        foreach (Treasure t in activeTreasures)
        {
            float d = (t.transform.position - from).sqrMagnitude;
            if (d < bestDistance) { bestDistance = d; best = t; }
        }
        return best;
    }
}
